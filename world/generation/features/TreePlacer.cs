using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Places at most one tree in each cell of CellSize × CellSize columns. Its spot and size depend on the seed and the
/// cell only, so every chunk a tree reaches draws the same tree.
/// </summary>
/// <param name="starters">Trees that always stand in their cell, whatever is around, instead of the tree that the seed would give.</param>
public class TreePlacer(int noiseSeed, TerrainShape shape, IReadOnlyList<TreePlan> starters)
{
    private const int CellSize = 8;
    private static readonly CellGrid Grid = new(CellSize);
    private const int MaxCanopyRadius = 3;
    /// <summary>The height above the surface, including the canopy.</summary>
    public const int MaxHeight = 16;
    /// <summary>The horizontal distance from the base, in blocks. A fallen trunk reaches farther than a canopy.</summary>
    public const int MaxSpread = 4;
    /// <summary>How far from its column a tree can write into a chunk's data, padding included.</summary>
    public const int Reach = ChunkData.PadSize + MaxSpread;
    public const int NodeClearance = 3;
    /// <summary>How much flatter than a ball boulders are. Their center is a little below the surface.</summary>
    private const double BoulderFlattening = 1.3;
    private const double BoulderSink = 0.6;
    /// <summary>Where strands of leaves hang from the canopy, seen from above.</summary>
    public static readonly Vector2I[] HangingStrands = [new(3, 1), new(-3, 0), new(1, -3), new(-1, 3)];

    private readonly Dictionary<Vector2I, TreePlan> _starterByCell = starters.ToDictionary(tree => Grid.GetCell(tree.Column));

    public IReadOnlyList<TreePlan> PlanTreesNearChunk(Vector2I chunkCorner, IReadOnlyList<NodePlan> nearbyNodes, IReadOnlyList<LandmarkPlan> nearbyLandmarks, IReadOnlyList<OldRoad> nearbyRoads)
    {
        List<TreePlan> trees = [];
        Vector2I firstColumn = chunkCorner - Vector2I.One * Reach;
        Vector2I lastColumn = chunkCorner + Vector2I.One * (ChunkData.ChunkSize - 1 + Reach);
        foreach (Vector2I cell in Grid.GetCells(firstColumn, lastColumn))
        {
            if (_starterByCell.TryGetValue(cell, out TreePlan? starter))
            {
                trees.Add(starter);
                continue;
            }
            TreePlan? tree = Plan(cell);
            if (tree == null)
                continue;
            bool isFree = !nearbyNodes.Any(node => node.IsFootprintWithin(NodeClearance, tree.Column))
                && !nearbyLandmarks.Any(landmark => landmark.IsNear(tree.Column))
                && !nearbyRoads.Any(road => road.Covers(tree.Column));
            if (isFree)
            {
                trees.Add(tree);
            }
        }
        return trees;
    }

    public void Draw(ChunkCanvas canvas, Vector3I chunkStart, IReadOnlyList<TreePlan> trees)
    {
        foreach (TreePlan tree in trees)
        {
            DrawTree(canvas, tree.Base - chunkStart, tree.Species, tree.TrunkHeight);
        }
    }

    private TreePlan? Plan(Vector2I cell)
    {
        SeededRandom rng = new((uint)GD.Hash(new Vector3I(cell.X, cell.Y, noiseSeed)));
        // Make every roll, even without a tree: each cell must always use the same number of rolls.
        double roll = rng.NextFraction();
        int offsetX = rng.NextInt(0, CellSize - 1);
        int offsetZ = rng.NextInt(0, CellSize - 1);
        long speciesRoll = rng.NextUInt();
        double heightRoll = rng.NextFraction();

        Vector2I column = cell * CellSize + new Vector2I(offsetX, offsetZ);
        BiomeDefinition biome = shape.GetBiome(column.X, column.Y);
        if (roll >= biome.TreeDensity)
            return null;
        Vector3I @base = new(column.X, shape.GetSurfaceHeight(column.X, column.Y), column.Y);
        if (@base.Y <= Terrain.WaterLevel || !biome.AllowsTreeAt(@base.Y))
            return null;
        TreeSpecies species = biome.TreeSpecies[(int)(speciesRoll % biome.TreeSpecies.Length)];
        int trunkHeight = Rounding.RoundToInt(Mathf.Lerp(species.MinTrunkHeight, species.MaxTrunkHeight, heightRoll));
        if (species.Canopy == CanopyShape.Fallen && !IsLevel(@base, GetFallenStep(trunkHeight), trunkHeight))
            return null;
        return new TreePlan(@base, species, trunkHeight);
    }

    /// <summary>A trunk with an even height lies along x, and one with an odd height along z.</summary>
    private static Vector3I GetFallenStep(int trunkHeight) => trunkHeight % 2 == 0 ? Vector3I.Right : Vector3I.Back;

    private bool IsLevel(Vector3I @base, Vector3I step, int length)
    {
        return Enumerable.Range(1, length - 1).All(index => shape.GetSurfaceHeight(@base.X + step.X * index, @base.Z + step.Z * index) == @base.Y);
    }

    /// <summary>
    /// Draws the tree, and leaves out what is outside the canvas. It doesn't need a world, so
    /// planted trees are drawn the same way.
    /// </summary>
    public static void DrawTree(ChunkCanvas canvas, Vector3I localBase, TreeSpecies species, int trunkHeight)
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

    private static void DrawTrunk(ChunkCanvas canvas, Vector3I localBase, Vector3I step, int length, BlockId logId)
    {
        for (int index = 0; index < length; index++)
        {
            canvas.PutOverAir(localBase + step * index, logId);
        }
    }

    /// <summary>top: just above the trunk. The shapes are described in TreeSpecies.Canopy.</summary>
    private static void DrawCanopy(ChunkCanvas canvas, Vector3I top, TreeSpecies species, int trunkHeight)
    {
        BlockId leavesId = species.LeavesBlock!.Id;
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

    private static void DrawConeCanopy(ChunkCanvas canvas, Vector3I top, int trunkHeight, BlockId leavesId)
    {
        DrawLeafDisc(canvas, top + Vector3I.Up, 0, leavesId);
        for (int layersDown = 0; layersDown < trunkHeight - 1; layersDown++)
        {
            // Radius 0 1 2, 1 2 3, 2 3 3...: two steps out, one step back, the ragged outline of a fir.
            int radius = Mathf.Min(layersDown / 3 + layersDown % 3, MaxCanopyRadius);
            DrawLeafDisc(canvas, top + Vector3I.Down * layersDown, radius, leavesId);
        }
    }

    private static void DrawHangingCanopy(ChunkCanvas canvas, Vector3I top, int trunkHeight, BlockId leavesId)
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

    private static void DrawBoulder(ChunkCanvas canvas, Vector3I localBase, int size, BlockId blockId)
    {
        // A bit more than a whole number, or single blocks would stick out on each side.
        double radius = size + 0.4;
        for (int y = -size; y < size + 1; y++)
        {
            for (int z = -size; z < size + 1; z++)
            {
                for (int x = -size; x < size + 1; x++)
                {
                    Vector3 fromCenter = new(x, (float)(y * BoulderFlattening + BoulderSink), z);
                    if (fromCenter.Length() < radius)
                    {
                        canvas.PutOverAir(localBase + new Vector3I(x, y, z), blockId);
                    }
                }
            }
        }
    }

    private static void DrawLeafSquare(ChunkCanvas canvas, Vector3I localCenter, int radius, BlockId leavesId)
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
    private static void DrawLeafDisc(ChunkCanvas canvas, Vector3I localCenter, int radius, BlockId leavesId)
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
