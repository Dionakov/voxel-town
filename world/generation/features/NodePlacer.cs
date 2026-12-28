using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Placement rules: docs/design/resource_nodes.md, part E.</summary>
public class NodePlacer
{
    private const int CellSize = 48;
    private static readonly CellGrid Grid = new(CellSize);
    private const double NodeChance = 0.35;
    private const int MinBlocksToCellEdge = 4;
    private const int SpotsTriedPerNode = 4;
    public const int MaxFootprintGroundRise = 1;

    private static readonly StringName[] StarterKinds = ["iron", "copper", "coal"];
    /// <summary>
    /// The design says 30 to 80 blocks. This is a little more than 30, to allow for
    /// rounding and for the size of the node.
    /// </summary>
    private const double StarterMinBlocksFromCenter = 32.0;
    private const double StarterMaxBlocksFromCenter = 78.0;
    private const int StarterLayoutsTried = 60;
    private static readonly double StarterAngleJitter = Mathf.DegToRad(20.0);
    private const double MinBlocksToStarter = 8.0;
    /// <summary>
    /// The first villager mines limestone, so a chest near the start must be close enough to it. With the size of the
    /// node, every block of it is 20 to 40 blocks from the center.
    /// </summary>
    private const double LimestoneMinBlocksFromCenter = 22.0;
    private const double LimestoneMaxBlocksFromCenter = 38.0;
    private const int LimestoneSpotsTried = 200;

    private static readonly float[] CenterWeightByPurity = [50.0f, 40.0f, 10.0f];
    private static readonly float[] FarWeightByPurity = [20.0f, 45.0f, 35.0f];
    private const double FarBlocksFromCenter = 1000.0;

    /// <summary>The chance that a rich node is pure. The others have normal purity.</summary>
    public const double RichPureChance = 0.3;

    private const int CellSalt = 0x0de5;
    private const int StarterSalt = 0x57a7;
    private const int LimestoneSalt = 0x11e5;

    private readonly int _seed;
    private readonly TerrainShape _shape;
    private readonly Dictionary<(StringName Kind, NodePurity Purity), BlockId> _blockIds;
    /// <summary>The kinds of nodes, in the order of their block ids.</summary>
    private readonly StringName[] _kinds;
    private readonly List<NodePlan> _starters;

    public NodePlacer(int noiseSeed, TerrainShape shape)
    {
        _seed = noiseSeed;
        _shape = shape;
        BlockType[] nodeBlocks = BlockRegistry.BlockTypes.Where(type => type.ResourceNode != null).ToArray();
        _blockIds = nodeBlocks.ToDictionary(type => (type.ResourceNode!.Kind, type.ResourceNode.Purity), type => type.Id);
        _kinds = nodeBlocks.Select(type => type.ResourceNode!.Kind).Distinct().ToArray();
        _starters = PlanStartersAroundCenter();
    }

    public IReadOnlyList<NodePlan> GetStarters() => _starters;

    public IReadOnlyList<NodePlan> PlanNodesNearChunk(Vector2I chunkCorner, int maxBlocksAway)
    {
        Vector2I firstColumn = chunkCorner - Vector2I.One * maxBlocksAway
            - new Vector2I(NodeFootprint.Size.X - 1, NodeFootprint.Size.Z - 1);
        Vector2I lastColumn = chunkCorner + Vector2I.One * (ChunkData.ChunkSize - 1 + maxBlocksAway);
        List<NodePlan> candidates = [.. _starters];
        foreach (Vector2I cell in Grid.GetCells(firstColumn, lastColumn))
        {
            NodePlan? node = PlanNodeOrNull(cell);
            if (node != null)
            {
                candidates.Add(node);
            }
        }
        return candidates.Where(node => node.Column == node.Column.Clamp(firstColumn, lastColumn)).ToList();
    }

    public IReadOnlyList<Vector3I> DrawAndGetAnchorsInChunk(ChunkCanvas canvas, Vector3I chunkStart, IEnumerable<NodePlan> nodes)
    {
        List<Vector3I> localAnchors = [];
        foreach (NodePlan node in nodes)
        {
            Vector3I localAnchor = node.Anchor - chunkStart;
            if (ChunkData.IsInsideChunk(localAnchor))
            {
                localAnchors.Add(localAnchor);
            }
            foreach (Vector3I cell in NodeFootprint.GetCells(localAnchor))
            {
                canvas.ForcePut(cell, cell == localAnchor ? node.BlockId : BlockId.NodeFiller);
            }
        }
        return localAnchors;
    }

    /// <summary>Plans the ore node of a landmark. It can be of any kind, but is never impure.</summary>
    public NodePlan PlanRichNode(Vector3I anchor, SeededRandom rng)
    {
        StringName kind = _kinds[rng.NextInt(0, _kinds.Length - 1)];
        NodePurity purity = rng.NextFraction() < RichPureChance ? NodePurity.Pure : NodePurity.Normal;
        return new NodePlan(anchor, _blockIds[(kind, purity)]);
    }

    public NodePlan? PlanNodeOrNull(Vector2I cell)
    {
        SeededRandom rng = new((uint)GD.Hash(new Vector4I(cell.X, cell.Y, _seed, CellSalt)));
        // Changing the order or the number of these rolls moves the nodes of every existing world.
        double nodeRoll = rng.NextFraction();
        List<Vector2I> spots = [];
        for (int spotIndex = 0; spotIndex < SpotsTriedPerNode; spotIndex++)
        {
            int offsetX = rng.NextInt(MinBlocksToCellEdge, CellSize - 1 - MinBlocksToCellEdge);
            int offsetZ = rng.NextInt(MinBlocksToCellEdge, CellSize - 1 - MinBlocksToCellEdge);
            spots.Add(cell * CellSize + new Vector2I(offsetX, offsetZ));
        }
        double kindRoll = rng.NextFraction();
        double purityRoll = rng.NextFraction();
        if (nodeRoll >= NodeChance)
            return null;

        Vector2I column = PickFirstFlatOrFlattestSpot(spots, _shape.GetSurfaceHeight);
        if (_starters.Any(starter => starter.Column.DistanceTo(column) < MinBlocksToStarter))
            return null;
        Godot.Collections.Dictionary<StringName, int> weightByKind = _shape.GetBiome(column.X, column.Y).WeightByNodeKind;
        if (weightByKind.Count == 0)
            return null;
        StringName kind = weightByKind.Keys.ElementAt(PickWeightedIndex([.. weightByKind.Values], kindRoll));
        NodePurity purity = (NodePurity)PickWeightedIndex(GetWeightByPurity(column.Length()), purityRoll);
        return BuildPlan(column, kind, purity);
    }

    public NodePlan FindNearest(Vector2I column)
    {
        NodePlan? nearest = null;
        double nearestDistance = double.PositiveInfinity;
        foreach (NodePlan starter in _starters)
        {
            if (starter.Column.DistanceTo(column) < nearestDistance)
            {
                nearest = starter;
                nearestDistance = starter.Column.DistanceTo(column);
            }
        }
        Vector2I centerCell = Grid.GetCell(column);
        int ring = 0;
        while (nearest == null || GetMinDistanceToRing(ring) < nearestDistance)
        {
            for (int cellZ = -ring; cellZ < ring + 1; cellZ++)
            {
                for (int cellX = -ring; cellX < ring + 1; cellX++)
                {
                    if (Mathf.Max(Mathf.Abs(cellX), Mathf.Abs(cellZ)) != ring)
                        continue;
                    NodePlan? node = PlanNodeOrNull(centerCell + new Vector2I(cellX, cellZ));
                    if (node != null && node.Column.DistanceTo(column) < nearestDistance)
                    {
                        nearest = node;
                        nearestDistance = node.Column.DistanceTo(column);
                    }
                }
            }
            ring += 1;
        }
        return nearest;
    }

    /// <summary>The first spot that is flat enough, or else the flattest one. Water counts as the steepest ground.</summary>
    public static Vector2I PickFirstFlatOrFlattestSpot(IReadOnlyList<Vector2I> spots, Func<int, int, int> getSurfaceHeight)
    {
        Vector2I flattest = spots[0];
        int smallestRise = 2 * Terrain.MaxSurfaceHeight;
        foreach (Vector2I spot in spots)
        {
            int[] heights = GetFootprintHeights(spot, getSurfaceHeight);
            int lowest = heights.Min();
            int rise = heights.Max() - lowest;
            if (lowest <= Terrain.WaterLevel)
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
        double remaining = roll0To1 * weights.Sum(weight => (double)weight);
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
        return CenterWeightByPurity
            .Zip(FarWeightByPurity, (center, far) => (float)Mathf.Lerp(center, far, blend))
            .ToArray();
    }

    private List<NodePlan> PlanStartersAroundCenter()
    {
        SeededRandom rng = new((uint)GD.Hash(new Vector2I(_seed, StarterSalt)));
        List<NodePlan> starters = [];
        for (int layoutIndex = 0; layoutIndex < StarterLayoutsTried; layoutIndex++)
        {
            starters = PlanStarterLayout(rng);
            if (starters.All(starter => starter.Anchor.Y >= Terrain.WaterLevel - 1))
                break;
        }
        return [.. starters, PlanStarterLimestone(starters)];
    }

    private NodePlan PlanStarterLimestone(IReadOnlyList<NodePlan> ores)
    {
        SeededRandom rng = new((uint)GD.Hash(new Vector2I(_seed, LimestoneSalt)));
        List<Vector2I> spots = Enumerable.Range(0, LimestoneSpotsTried)
            .Select(_ => PickSpot(rng, 0.0f, (float)Math.Tau, LimestoneMinBlocksFromCenter, LimestoneMaxBlocksFromCenter))
            .Where(spot => ores.All(ore => ore.Column.DistanceTo(spot) >= MinBlocksToStarter))
            .ToList();
        return BuildPlan(PickFirstFlatOrFlattestSpot(spots, _shape.GetSurfaceHeight), "limestone", PickStarterPurity(rng));
    }

    private static NodePurity PickStarterPurity(SeededRandom rng) => rng.NextFraction() < 0.5f ? NodePurity.Impure : NodePurity.Normal;

    /// <summary>A random column between two angles, in radians, and between two distances from the center.</summary>
    private static Vector2I PickSpot(SeededRandom rng, float firstAngle, float lastAngle, double minDistance, double maxDistance)
    {
        float angle = rng.NextFloat(firstAngle, lastAngle);
        float distance = rng.NextFloat((float)minDistance, (float)maxDistance);
        return (Vector2I)(Vector2.FromAngle(angle) * distance).RoundHalfAwayFromZero();
    }

    private List<NodePlan> PlanStarterLayout(SeededRandom rng)
    {
        List<NodePlan> starters = [];
        double angleBetweenStarters = Math.Tau / StarterKinds.Length;
        double firstAngle = rng.NextFloat(0.0f, (float)Math.Tau);
        for (int index = 0; index < StarterKinds.Length; index++)
        {
            double middleAngle = firstAngle + angleBetweenStarters * index;
            List<Vector2I> spots = [];
            for (int spotIndex = 0; spotIndex < SpotsTriedPerNode; spotIndex++)
            {
                double angle = middleAngle + rng.NextFloat((float)-StarterAngleJitter, (float)StarterAngleJitter);
                double distance = rng.NextFloat((float)StarterMinBlocksFromCenter, (float)StarterMaxBlocksFromCenter);
                spots.Add((Vector2I)(Vector2.FromAngle((float)angle) * (float)distance).RoundHalfAwayFromZero());
            }
            NodePurity purity = PickStarterPurity(rng);
            starters.Add(BuildPlan(PickFirstFlatOrFlattestSpot(spots, _shape.GetSurfaceHeight), StarterKinds[index], purity));
        }
        return starters;
    }

    private NodePlan BuildPlan(Vector2I column, StringName kind, NodePurity purity)
    {
        int lowestGroundBlockY = GetFootprintHeights(column, _shape.GetSurfaceHeight).Min() - 1;
        return new NodePlan(new Vector3I(column.X, lowestGroundBlockY, column.Y), _blockIds[(kind, purity)]);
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
}
