using System.Collections.Generic;
using System.Linq;
using System;
using Godot;

namespace VoxelTown;

/// <summary>Placement rules: docs/design/resource_nodes.md, part E.</summary>
public class NodePlacer
{
    public const int CellSize = 48;
    public const double NodeChance = 0.35;
    public const int MinBlocksToCellEdge = 4;
    public const int SpotsTriedPerNode = 4;
    public const int MaxFootprintGroundRise = 1;

    public static readonly StringName[] StarterKinds = ["iron", "copper", "coal"];
    /// <summary>The design says 30 to 80: this leaves room for rounding and for the rest of the footprint.</summary>
    public const double StarterMinBlocksFromCenter = 32.0;
    public const double StarterMaxBlocksFromCenter = 78.0;
    public const int StarterLayoutsTried = 60;
    public static readonly double StarterAngleJitter = Mathf.DegToRad(20.0);
    public const double MinBlocksToStarter = 8.0;

    public static readonly float[] CenterWeightByPurity = [50.0f, 40.0f, 10.0f];
    public static readonly float[] FarWeightByPurity = [20.0f, 45.0f, 35.0f];
    public const double FarBlocksFromCenter = 1000.0;

    /// <summary>The rest of the rich nodes have normal purity.</summary>
    public const double RichPureChance = 0.3;

    private const int CellSalt = 0x0de5;
    private const int StarterSalt = 0x57a7;

    public class NodePlan
    {
        public Vector3I Anchor { get; set; }
        public int BlockId { get; set; }

        public NodePlan(Vector3I nodeAnchor, int nodeBlockId)
        {
            Anchor = nodeAnchor;
            BlockId = nodeBlockId;
        }

        public Vector2I GetColumn() => new Vector2I(Anchor.X, Anchor.Z);

        public bool IsFootprintWithin(int maxBlocks, Vector2I column)
        {
            Vector2I first = GetColumn() - Vector2I.One * maxBlocks;
            Vector2I last = GetColumn() + new Vector2I(NodeFootprint.Size.X - 1, NodeFootprint.Size.Z - 1) + Vector2I.One * maxBlocks;
            return column == column.Clamp(first, last);
        }
    }

    private int _seed;
    private TerrainShape _shape;
    private readonly Dictionary<StringName, int[]> _blockIdsByKindAndPurity = [];
    private List<NodePlacer.NodePlan> _starters = [];

    public NodePlacer(int noiseSeed, TerrainShape shape)
    {
        _seed = noiseSeed;
        _shape = shape;
        foreach (BlockType type in BlockRegistry.BlockTypes)
        {
            if (type.ResourceNode == null)
                continue;
            int[] blockIds = _blockIdsByKindAndPurity.GetValueOrDefault(type.ResourceNode.Kind, [0, 0, 0]);
            blockIds[(int)type.ResourceNode.Purity] = type.Id;
            _blockIdsByKindAndPurity[type.ResourceNode.Kind] = blockIds;
        }
        _starters = PlanStartersAroundCenter();
    }

    public List<NodePlacer.NodePlan> GetStarters() => _starters;

    public List<NodePlacer.NodePlan> PlanNodesNearChunk(Vector2I chunkCorner, int maxBlocksAway)
    {
        Vector2I firstColumn = chunkCorner - Vector2I.One * maxBlocksAway
            - new Vector2I(NodeFootprint.Size.X - 1, NodeFootprint.Size.Z - 1);
        Vector2I lastColumn = chunkCorner + Vector2I.One * (ChunkData.ChunkSize - 1 + maxBlocksAway);
        Vector2I firstCell = GetCell(firstColumn);
        Vector2I lastCell = GetCell(lastColumn);
        List<NodePlacer.NodePlan> candidates = [.. _starters];
        for (int cellZ = firstCell.Y; cellZ < lastCell.Y + 1; cellZ++)
        {
            for (int cellX = firstCell.X; cellX < lastCell.X + 1; cellX++)
            {
                NodePlacer.NodePlan node = PlanNodeOrNull(new Vector2I(cellX, cellZ));
                if (node != null)
                {
                    candidates.Add(node);
                }
            }
        }
        return candidates.Where(node => node.GetColumn() == node.GetColumn().Clamp(firstColumn, lastColumn)).ToList();
    }

    public List<Vector3I> DrawAndGetAnchorsInChunk(ChunkCanvas canvas, Vector3I chunkStart, List<NodePlacer.NodePlan> nodes)
    {
        List<Vector3I> localAnchors = [];
        foreach (NodePlacer.NodePlan node in nodes)
        {
            Vector3I localAnchor = node.Anchor - chunkStart;
            if (ChunkData.IsInsideChunk(localAnchor))
            {
                localAnchors.Add(localAnchor);
            }
            foreach (Vector3I cell in NodeFootprint.GetCells(localAnchor))
            {
                canvas.ForcePut(cell, cell == localAnchor ? node.BlockId : BlockRegistry.NodeFillerId);
            }
        }
        return localAnchors;
    }

    /// <summary>For the ore of a landmark: any kind, never impure.</summary>
    public NodePlacer.NodePlan PlanRichNode(Vector3I anchor, RandomNumberGenerator rng)
    {
        List<StringName> kinds = [.. _blockIdsByKindAndPurity.Keys];
        StringName kind = kinds[rng.RandiRange(0, kinds.Count - 1)];
        int purity = rng.Randf() < RichPureChance ? (int)NodePurity.Pure : (int)NodePurity.Normal;
        return new NodePlan(anchor, _blockIdsByKindAndPurity[kind][purity]);
    }

    public NodePlacer.NodePlan PlanNodeOrNull(Vector2I cell)
    {
        RandomNumberGenerator rng = new();
        rng.Seed = (uint)GD.Hash(new Vector4I(cell.X, cell.Y, _seed, CellSalt));
        // Changing the order or the number of these rolls moves the nodes of every existing world.
        double nodeRoll = rng.Randf();
        List<Vector2I> spots = [];
        for (int spotIndex = 0; spotIndex < SpotsTriedPerNode; spotIndex++)
        {
            int offsetX = rng.RandiRange(MinBlocksToCellEdge, CellSize - 1 - MinBlocksToCellEdge);
            int offsetZ = rng.RandiRange(MinBlocksToCellEdge, CellSize - 1 - MinBlocksToCellEdge);
            spots.Add(cell * CellSize + new Vector2I(offsetX, offsetZ));
        }
        double kindRoll = rng.Randf();
        double purityRoll = rng.Randf();
        if (nodeRoll >= NodeChance)
            return null;

        Vector2I column = PickFirstFlatOrFlattestSpot(spots, _shape.GetSurfaceHeight);
        foreach (NodePlacer.NodePlan starter in _starters)
        {
            if (starter.GetColumn().DistanceTo(column) < MinBlocksToStarter)
                return null;
        }
        Godot.Collections.Dictionary<StringName, int> weightByKind = _shape.GetBiome(column.X, column.Y).WeightByNodeKind;
        if (weightByKind.Count == 0)
            return null;
        StringName kind = weightByKind.Keys.ElementAt(PickWeightedIndex([.. weightByKind.Values], kindRoll));
        int purity = PickWeightedIndex(GetWeightByPurity(column.Length()), purityRoll);
        return BuildPlan(column, kind, purity);
    }

    public NodePlacer.NodePlan FindNearest(Vector2I column)
    {
        NodePlacer.NodePlan nearest = null;
        double nearestDistance = double.PositiveInfinity;
        foreach (NodePlacer.NodePlan starter in _starters)
        {
            if (starter.GetColumn().DistanceTo(column) < nearestDistance)
            {
                nearest = starter;
                nearestDistance = starter.GetColumn().DistanceTo(column);
            }
        }
        Vector2I centerCell = GetCell(column);
        int ring = 0;
        while (GetMinDistanceToRing(ring) < nearestDistance)
        {
            for (int cellZ = -ring; cellZ < ring + 1; cellZ++)
            {
                for (int cellX = -ring; cellX < ring + 1; cellX++)
                {
                    if (Mathf.Max(Mathf.Abs(cellX), Mathf.Abs(cellZ)) != ring)
                        continue;
                    NodePlacer.NodePlan node = PlanNodeOrNull(centerCell + new Vector2I(cellX, cellZ));
                    if (node != null && node.GetColumn().DistanceTo(column) < nearestDistance)
                    {
                        nearest = node;
                        nearestDistance = node.GetColumn().DistanceTo(column);
                    }
                }
            }
            ring += 1;
        }
        return nearest;
    }

    /// <summary>Water counts as the steepest ground.</summary>
    public static Vector2I PickFirstFlatOrFlattestSpot(List<Vector2I> spots, Func<int, int, int> getSurfaceHeight)
    {
        Vector2I flattest = spots[0];
        int smallestRise = 2 * Terrain.MaxSurfaceHeight;
        foreach (Vector2I spot in spots)
        {
            int[] heights = GetFootprintHeights(spot, getSurfaceHeight);
            heights.Sort();
            int rise = heights[^1] - heights[0];
            if (heights[0] <= Terrain.WaterLevel)
            {
                rise += Terrain.MaxSurfaceHeight;
            }
            if (rise <= MaxFootprintGroundRise)
                return spot;
            if (rise < smallestRise)
            {
                flattest = spot;
                smallestRise = rise;
            }
        }
        return flattest;
    }

    public static int PickWeightedIndex(float[] weights, double roll0To1)
    {
        double total = 0.0;
        foreach (double weight in weights)
        {
            total += weight;
        }
        double remaining = roll0To1 * total;
        for (int index = 0; index < weights.Length; index++)
        {
            remaining -= weights[index];
            if (remaining < 0.0)
                return index;
        }
        return weights.Length - 1;
    }

    public static float[] GetWeightByPurity(double distanceFromCenter)
    {
        double blend = Mathf.Clamp(distanceFromCenter / FarBlocksFromCenter, 0.0, 1.0);
        List<float> weights = [];
        for (int purity = 0; purity < CenterWeightByPurity.Length; purity++)
        {
            weights.Add((float)Mathf.Lerp((double)CenterWeightByPurity[purity], (double)FarWeightByPurity[purity], blend));
        }
        return weights.ToArray();
    }

    private List<NodePlacer.NodePlan> PlanStartersAroundCenter()
    {
        RandomNumberGenerator rng = new();
        rng.Seed = (uint)GD.Hash(new Vector2I(_seed, StarterSalt));
        List<NodePlacer.NodePlan> starters = [];
        for (int layoutIndex = 0; layoutIndex < StarterLayoutsTried; layoutIndex++)
        {
            starters = PlanStarterLayout(rng);
            if (starters.All(starter => starter.Anchor.Y >= Terrain.WaterLevel - 1))
                break;
        }
        return starters;
    }

    private List<NodePlacer.NodePlan> PlanStarterLayout(RandomNumberGenerator rng)
    {
        List<NodePlacer.NodePlan> starters = [];
        double angleBetweenStarters = Math.Tau / StarterKinds.Length;
        double firstAngle = rng.RandfRange(0.0f, (float)Math.Tau);
        for (int index = 0; index < StarterKinds.Length; index++)
        {
            double middleAngle = firstAngle + angleBetweenStarters * index;
            List<Vector2I> spots = [];
            for (int spotIndex = 0; spotIndex < SpotsTriedPerNode; spotIndex++)
            {
                double angle = middleAngle + rng.RandfRange((float)-StarterAngleJitter, (float)StarterAngleJitter);
                double distance = rng.RandfRange((float)StarterMinBlocksFromCenter, (float)StarterMaxBlocksFromCenter);
                spots.Add((Vector2I)(Vector2.FromAngle((float)angle) * (float)distance).RoundHalfAwayFromZero());
            }
            int purity = rng.Randf() < 0.5f ? (int)NodePurity.Impure : (int)NodePurity.Normal;
            starters.Add(BuildPlan(PickFirstFlatOrFlattestSpot(spots, _shape.GetSurfaceHeight), StarterKinds[index], purity));
        }
        return starters;
    }

    private NodePlacer.NodePlan BuildPlan(Vector2I column, StringName kind, int purity)
    {
        int[] heights = GetFootprintHeights(column, _shape.GetSurfaceHeight);
        heights.Sort();
        int lowestGroundBlockY = heights[0] - 1;
        return new NodePlan(new Vector3I(column.X, lowestGroundBlockY, column.Y), _blockIdsByKindAndPurity[kind][purity]);
    }

    private static int[] GetFootprintHeights(Vector2I column, Func<int, int, int> getSurfaceHeight)
    {
        List<int> heights = [];
        for (int dz = 0; dz < NodeFootprint.Size.Z; dz++)
        {
            for (int dx = 0; dx < NodeFootprint.Size.X; dx++)
            {
                heights.Add(getSurfaceHeight(column.X + dx, column.Y + dz));
            }
        }
        return heights.ToArray();
    }

    private static int GetMinDistanceToRing(int ring)
    {
        int wholeCellsBetween = Mathf.Max(ring - 1, 0);
        return wholeCellsBetween * CellSize;
    }

    private static Vector2I GetCell(Vector2I column) => (Vector2I)((Vector2)column / CellSize).Floor();
}
