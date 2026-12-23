using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// At most one tree per CELL_SIZE² cell of columns. Its spot and size depend on the seed and the
/// cell only, so every chunk a tree reaches draws the same tree.
/// </summary>
public class TreePlacer
{
    public const int CellSize = 8;
    public const int MaxCanopyRadius = 3;
    /// <summary>Above the surface, canopy included.</summary>
    public const int MaxHeight = 16;
    /// <summary>Sideways from the base, in blocks: a fallen trunk goes farther than a canopy.</summary>
    public const int MaxSpread = 4;
    /// <summary>How far from its column a tree can write into a chunk's data, padding included.</summary>
    public const int Reach = ChunkData.PadSize + MaxSpread;
    public const int NodeClearance = 3;
    /// <summary>Boulders are flatter than a ball, and their center is a little under the surface.</summary>
    public const double BoulderFlattening = 1.3;
    public const double BoulderSink = 0.6;
    /// <summary>Where leaves hang from the canopy, seen from above.</summary>
    public static readonly Vector2I[] HangingStrands = [new Vector2I(3, 1), new Vector2I(-3, 0), new Vector2I(1, -3), new Vector2I(-1, 3)];

    public class TreePlan
    {
        public Vector3I Base { get; set; }
        public TreeSpecies Species { get; set; }
        public int TrunkHeight { get; set; }

        public TreePlan(Vector3I treeBase, TreeSpecies treeSpecies, int treeTrunkHeight)
        {
            Base = treeBase;
            Species = treeSpecies;
            TrunkHeight = treeTrunkHeight;
        }
    }

    private int _seed;
    private TerrainShape _shape;

    public TreePlacer(int noiseSeed, TerrainShape shape)
    {
        _seed = noiseSeed;
        _shape = shape;
    }

    public List<TreePlacer.TreePlan> PlanTreesNearChunk(Vector2I chunkCorner, List<NodePlacer.NodePlan> nearbyNodes, List<LandmarkPlan> landmarks = null)
    {
        landmarks ??= [];
        List<TreePlacer.TreePlan> trees = [];
        Vector2I firstCell = GetCell(chunkCorner - Vector2I.One * Reach);
        Vector2I lastCell = GetCell(chunkCorner + Vector2I.One * (ChunkData.ChunkSize - 1 + Reach));
        for (int cellZ = firstCell.Y; cellZ < lastCell.Y + 1; cellZ++)
        {
            for (int cellX = firstCell.X; cellX < lastCell.X + 1; cellX++)
            {
                TreePlacer.TreePlan tree = Plan(new Vector2I(cellX, cellZ));
                if (tree == null || IsNearNode(tree, nearbyNodes))
                    continue;
                if (!landmarks.Any(landmark => landmark.IsNear(new Vector2I(tree.Base.X, tree.Base.Z))))
                {
                    trees.Add(tree);
                }
            }
        }
        return trees;
    }

    public void Draw(ChunkCanvas canvas, Vector3I chunkStart, List<TreePlacer.TreePlan> trees)
    {
        foreach (TreePlacer.TreePlan tree in trees)
        {
            DrawTree(canvas, tree.Base - chunkStart, tree.Species, tree.TrunkHeight);
        }
    }

    private Vector2I GetCell(Vector2I column) =>
        new Vector2I(Mathf.FloorToInt(column.X / (double)CellSize), Mathf.FloorToInt(column.Y / (double)CellSize));

    private TreePlacer.TreePlan Plan(Vector2I cell)
    {
        RandomNumberGenerator rng = new();
        rng.Seed = (uint)GD.Hash(new Vector3I(cell.X, cell.Y, _seed));
        // Every roll is made, tree or not: the draws must not shift from one cell to the next.
        double roll = rng.Randf();
        int offsetX = rng.RandiRange(0, CellSize - 1);
        int offsetZ = rng.RandiRange(0, CellSize - 1);
        long speciesRoll = rng.Randi();
        double heightRoll = rng.Randf();

        Vector2I column = cell * CellSize + new Vector2I(offsetX, offsetZ);
        BiomeDefinition biome = _shape.GetBiome(column.X, column.Y);
        if (roll >= biome.TreeDensity)
            return null;
        Vector3I @base = new Vector3I(column.X, _shape.GetSurfaceHeight(column.X, column.Y), column.Y);
        if (@base.Y <= Terrain.WaterLevel || !biome.AllowsTreeAt(@base.Y))
            return null;
        TreeSpecies species = biome.TreeSpecies[(int)(speciesRoll % biome.TreeSpecies.Length)];
        int trunkHeight = Rounding.RoundToInt(Mathf.Lerp(species.MinTrunkHeight, species.MaxTrunkHeight, heightRoll));
        if (species.Canopy == CanopyShape.Fallen && !IsLevel(@base, GetFallenStep(trunkHeight), trunkHeight))
            return null;
        return new TreePlan(@base, species, trunkHeight);
    }

    /// <summary>Even trunks lie along x, odd ones along z.</summary>
    private static Vector3I GetFallenStep(int trunkHeight) => trunkHeight % 2 == 0 ? Vector3I.Right : Vector3I.Back;

    private bool IsLevel(Vector3I @base, Vector3I step, int length)
    {
        return Enumerable.Range(1, length - 1).All(index => _shape.GetSurfaceHeight(@base.X + step.X * index, @base.Z + step.Z * index) == @base.Y);
    }

    private bool IsNearNode(TreePlacer.TreePlan tree, List<NodePlacer.NodePlan> nearbyNodes)
    {
        foreach (NodePlacer.NodePlan node in nearbyNodes)
        {
            if (node.IsFootprintWithin(NodeClearance, new Vector2I(tree.Base.X, tree.Base.Z)))
                return true;
        }
        return false;
    }

    private void DrawTree(ChunkCanvas canvas, Vector3I localBase, TreeSpecies species, int trunkHeight)
    {
        bool isAboveChunk = localBase.Y >= ChunkData.ChunkSize + ChunkData.PadSize;
        bool isBelowChunk = localBase.Y + MaxHeight < -ChunkData.PadSize;
        if (isAboveChunk || isBelowChunk)
            return;
        switch (species.Canopy)
        {
            case CanopyShape.Boulder:
                DrawBoulder(canvas, localBase, trunkHeight, species.LogBlock.Id);
                break;
            case CanopyShape.Fallen:
                DrawTrunk(canvas, localBase, GetFallenStep(trunkHeight), trunkHeight, species.LogBlock.Id);
                break;
            default:
                DrawTrunk(canvas, localBase, Vector3I.Up, trunkHeight, species.LogBlock.Id);
                DrawCanopy(canvas, localBase + Vector3I.Up * trunkHeight, species, trunkHeight);
                break;
        }
    }

    private void DrawTrunk(ChunkCanvas canvas, Vector3I localBase, Vector3I step, int length, int logId)
    {
        for (int index = 0; index < length; index++)
        {
            canvas.PutOverAir(localBase + step * index, logId);
        }
    }

    /// <summary>top: just above the trunk. The shapes are described in TreeSpecies.Canopy.</summary>
    private void DrawCanopy(ChunkCanvas canvas, Vector3I top, TreeSpecies species, int trunkHeight)
    {
        int leavesId = species.LeavesBlock.Id;
        switch (species.Canopy)
        {
            case CanopyShape.Round:
                DrawLeafSquare(canvas, top + Vector3I.Down * 2, 2, leavesId);
                DrawLeafSquare(canvas, top + Vector3I.Down, 2, leavesId);
                DrawLeafSquare(canvas, top, 1, leavesId);
                break;
            case CanopyShape.Cone:
                DrawConeCanopy(canvas, top, trunkHeight, leavesId);
                break;
            case CanopyShape.Column:
                DrawLeafDisc(canvas, top + Vector3I.Up, 0, leavesId);
                DrawLeafDisc(canvas, top, 1, leavesId);
                for (int layersDown = 1; layersDown < trunkHeight - 3; layersDown++)
                {
                    DrawLeafDisc(canvas, top + Vector3I.Down * layersDown, 2, leavesId);
                }
                break;
            case CanopyShape.Flat:
                DrawLeafDisc(canvas, top + Vector3I.Down, MaxCanopyRadius, leavesId);
                DrawLeafDisc(canvas, top, 1, leavesId);
                break;
            case CanopyShape.Hanging:
                DrawHangingCanopy(canvas, top, trunkHeight, leavesId);
                break;
        }
    }

    private void DrawConeCanopy(ChunkCanvas canvas, Vector3I top, int trunkHeight, int leavesId)
    {
        DrawLeafDisc(canvas, top + Vector3I.Up, 0, leavesId);
        for (int layersDown = 0; layersDown < trunkHeight - 1; layersDown++)
        {
            // Radius 0 1 2, 1 2 3, 2 3 3...: two steps out, one step back, the ragged outline of a fir.
            int radius = Mathf.Min(layersDown / 3 + layersDown % 3, MaxCanopyRadius);
            DrawLeafDisc(canvas, top + Vector3I.Down * layersDown, radius, leavesId);
        }
    }

    private void DrawHangingCanopy(ChunkCanvas canvas, Vector3I top, int trunkHeight, int leavesId)
    {
        DrawLeafDisc(canvas, top + Vector3I.Down * 2, MaxCanopyRadius, leavesId);
        DrawLeafDisc(canvas, top + Vector3I.Down, MaxCanopyRadius, leavesId);
        DrawLeafDisc(canvas, top, 2, leavesId);
        foreach (Vector2I strand in HangingStrands)
        {
            // 3 to 5 blocks, so that the strands of a tree don't all end at the same height.
            int strandLength = 3 + Mathf.PosMod(strand.X + trunkHeight, 3);
            for (int blockIndex = 0; blockIndex < strandLength; blockIndex++)
            {
                canvas.PutOverAir(top + new Vector3I(strand.X, -3 - blockIndex, strand.Y), leavesId);
            }
        }
    }

    private void DrawBoulder(ChunkCanvas canvas, Vector3I localBase, int size, int blockId)
    {
        // A bit more than a whole number, or single blocks would stick out on each side.
        double radius = size + 0.4;
        for (int y = -size; y < size + 1; y++)
        {
            for (int z = -size; z < size + 1; z++)
            {
                for (int x = -size; x < size + 1; x++)
                {
                    Vector3 fromCenter = new Vector3(x, (float)(y * BoulderFlattening + BoulderSink), z);
                    if (fromCenter.Length() < radius)
                    {
                        canvas.PutOverAir(localBase + new Vector3I(x, y, z), blockId);
                    }
                }
            }
        }
    }

    private void DrawLeafSquare(ChunkCanvas canvas, Vector3I localCenter, int radius, int leavesId)
    {
        for (int z = -radius; z < radius + 1; z++)
        {
            for (int x = -radius; x < radius + 1; x++)
            {
                canvas.PutOverAir(localCenter + new Vector3I(x, 0, z), leavesId);
            }
        }
    }

    /// <summary>A square without its corners.</summary>
    private void DrawLeafDisc(ChunkCanvas canvas, Vector3I localCenter, int radius, int leavesId)
    {
        for (int z = -radius; z < radius + 1; z++)
        {
            for (int x = -radius; x < radius + 1; x++)
            {
                if (radius == 0 || Mathf.Abs(x) + Mathf.Abs(z) < radius * 2)
                {
                    canvas.PutOverAir(localCenter + new Vector3I(x, 0, z), leavesId);
                }
            }
        }
    }
}
