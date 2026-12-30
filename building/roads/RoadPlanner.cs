using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Finds the best way for a road between two points, and divides it into construction sites for the builders.</summary>
public class RoadPlanner(RoadKind kind, IBlockSpace blocks, WalkGrid grid)
{
    /// <summary>The length of road in one construction site, in blocks. Short sites are faster to save and to build.</summary>
    private const int PartLength = 24;
    /// <summary>
    /// How many cells to explore before giving up. It is enough for a few hundred blocks around some hills and lakes.
    /// </summary>
    private const int MaxCells = 40000;
    /// <summary>The extra cost of each block up or down.</summary>
    private const float HeightCost = 2.0f;
    /// <summary>The cost of each block over water.</summary>
    private const float BridgeCost = 5.0f;
    /// <summary>The cost of each block through a hill.</summary>
    private const float TunnelCost = 6.0f;
    /// <summary>The extra cost of each block beside a chest, for a kind of road that avoids chests.</summary>
    private const float ChestCost = 30.0f;
    /// <summary>The cost of each block that already has a road. It is low, so that a new road uses the existing ones.</summary>
    private const float BuiltCost = 0.5f;
    /// <summary>
    /// The estimated cost of each block that is left. It is a little more than the real cost of a block, which makes
    /// the search for long roads much faster. The result can be slightly worse than the best way.
    /// </summary>
    private const float EstimatedCost = 1.1f;
    /// <summary>
    /// How far from the click to look for the start or end of the road, horizontally and in blocks. It
    /// is enough to get out of a house.
    /// </summary>
    private const int MaxDistanceToEnd = 10;
    /// <summary>How far below the click to look for the ground, in blocks, because the click can be on a roof.</summary>
    private const int MaxDepthOfEnd = 12;
    private static readonly Vector3I[] Sides = [Vector3I.Right, Vector3I.Left, Vector3I.Back, Vector3I.Forward];

    /// <summary>
    /// The heights at which a second lane can't be built beside the road where it goes up or down. Digging there
    /// would remove the ground or the roof of the other lane.
    /// </summary>
    private static readonly int[] HeightsOfStep = [-2, -1, 1, 2];

    /// <summary>Where a lane can be compared with the middle of the road, to follow ground that slopes to the side.</summary>
    private static readonly int[] LaneHeights = [0, 1, -1];

    private static readonly Vector3I[] Moves =
        (from direction in Sides
         from height in new[] { 0, 1, -1 }
         select direction + height * Vector3I.Up).ToArray();

    private readonly RoadGround _ground = new(kind, blocks, grid);

    /// <summary>
    /// The construction sites for a road between two points. Empty if the whole road already exists.
    /// Null if there is no possible way.
    /// </summary>
    /// <param name="from">The block that the player clicked for one end. If the road can't start there, it starts beside that block, or outside if it is part of a house.</param>
    /// <param name="to">The block that the player clicked for the other end, with the same rules.</param>
    /// <param name="sites">The construction sites that already exist. The road goes around them, but connects to planned roads of the same kind.</param>
    public IReadOnlyList<ConstructionSite>? Plan(Vector3I from, Vector3I to, IReadOnlyCollection<ConstructionSite> sites)
    {
        HashSet<Vector3I> planned = ListCells(sites.Where(IsSameKind)).Select(cell => cell - kind.Height * Vector3I.Up).ToHashSet();
        List<Vector3I> buildings = ListCells(sites.Where(site => !site.IsRoad)).ToList();
        // A road can cross planned rails, but not on a plant: only one of the two sites could remove it.
        IEnumerable<Vector3I> plants = ListCells(sites.Where(site => site.IsRoad && !IsSameKind(site))).Where(cell => BlockRegistry.IsPlant(blocks.GetBlock(cell)));
        HashSet<Vector3I> reserved = [.. buildings, .. buildings.Select(cell => cell + Vector3I.Up), .. buildings.Select(cell => cell + Vector3I.Down), .. plants];
        if (FindEnd(from, to) is not Vector3I start || FindEnd(to, from) is not Vector3I end || FindWay(start, end, IsFree, planned) is not List<Vector3I> way)
            return null;
        List<Vector3I> toBuild = way.Where(cell => !IsBuilt(cell) && !planned.Contains(cell)).ToList();
        HashSet<Vector3I> onWay = [.. way];
        return toBuild.Chunk(PartLength).Select(part => CreateSite(part, onWay, reserved, planned)).OfType<ConstructionSite>().ToList();

        bool IsSameKind(ConstructionSite site) => site.Design.SpecialBlock == kind.BlockKey;

        bool IsFree(Vector3I feet) => _ground.CanPass(feet) && !reserved.Contains(feet);

        Vector3I? FindEnd(Vector3I clicked, Vector3I other) =>
            new[] { clicked + Vector3I.Up }
                .Concat(ListBeside(clicked).OrderBy(cell => cell.Y).ThenBy(cell => (cell - other).LengthSquared()))
                .Concat(ListAround(clicked))
                .Where(feet => IsFree(feet) && !_ground.NeedsWork(feet))
                .Cast<Vector3I?>()
                .FirstOrDefault();
    }

    /// <summary>
    /// The cells beside a clicked block, at the same height or one block higher. Rails to a chest must be at the same
    /// height, because a minecart only unloads there.
    /// </summary>
    private IEnumerable<Vector3I> ListBeside(Vector3I clicked) => Sides
        .Concat(IsChestForRails(clicked) ? [] : Sides.Select(side => side + Vector3I.Up))
        .Select(side => clicked + side);

    /// <summary>The cells around a clicked block, nearest first, to find the ground outside a house.</summary>
    private IEnumerable<Vector3I> ListAround(Vector3I clicked) => IsChestForRails(clicked)
        ? []
        : from x in Enumerable.Range(-MaxDistanceToEnd, 2 * MaxDistanceToEnd + 1)
          from z in Enumerable.Range(-MaxDistanceToEnd, 2 * MaxDistanceToEnd + 1)
          orderby x * x + z * z
          from depth in Enumerable.Range(0, MaxDepthOfEnd + 1)
          select clicked + new Vector3I(x, 1 - depth, z);

    private bool IsChestForRails(Vector3I clicked) => kind == RoadKind.Railway && GetType(clicked).Key == Chests.BlockKey;

    private static IEnumerable<Vector3I> ListCells(IEnumerable<ConstructionSite> sites) => sites.SelectMany(site => site.Cells).Select(entry => entry.Key);

    /// <summary>The cells of the cheapest way, from the first one to the last one. Null if there is none.</summary>
    private List<Vector3I>? FindWay(Vector3I from, Vector3I to, Func<Vector3I, bool> canPass, HashSet<Vector3I> planned)
    {
        Dictionary<Vector3I, float> costs = new() { [from] = 0.0f };
        Dictionary<Vector3I, Vector3I> previous = [];
        // The cost of each cell, kept because a cell is reached from several sides. Null where the road can't go.
        Dictionary<Vector3I, float?> groundCosts = [];
        PriorityQueue<Vector3I, float> toExplore = new([(from, 0.0f)]);
        while (toExplore.TryDequeue(out Vector3I cell, out _) && costs.Count < MaxCells)
        {
            if (cell == to)
                return FollowBack(previous, to);
            foreach (Vector3I next in Moves.Select(move => cell + move))
            {
                if (GetCost(next) is not float groundCost)
                    continue;
                float cost = costs[cell] + groundCost + HeightCost * Math.Abs(next.Y - cell.Y);
                bool isBetter = cost < costs.GetValueOrDefault(next, float.PositiveInfinity);
                if (isBetter && _ground.CanStep(cell, next))
                {
                    costs[next] = cost;
                    previous[next] = cell;
                    toExplore.Enqueue(next, cost + EstimatedCost * (Math.Abs(to.X - next.X) + Math.Abs(to.Z - next.Z)));
                }
            }
        }
        return null;

        float? GetCost(Vector3I feet)
        {
            if (!groundCosts.TryGetValue(feet, out float? cost))
            {
                cost = canPass(feet) ? (planned.Contains(feet) ? BuiltCost : GetGroundCost(feet)) + (feet != to && IsTooCloseToChest(feet) ? ChestCost : 0.0f) : null;
                groundCosts[feet] = cost;
            }
            return cost;
        }
    }

    private float GetGroundCost(Vector3I feet)
    {
        if (IsBuilt(feet))
            return BuiltCost;
        if (_ground.NeedsBridge(feet))
            return BridgeCost;
        return _ground.NeedsDigging(feet) ? TunnelCost : 1.0f;
    }

    private static List<Vector3I> FollowBack(Dictionary<Vector3I, Vector3I> previous, Vector3I end)
    {
        List<Vector3I> way = [end];
        while (previous.TryGetValue(way[^1], out Vector3I cell))
        {
            way.Add(cell);
        }
        way.Reverse();
        return way;
    }

    private bool IsTooCloseToChest(Vector3I feet) => kind.AvoidsChests && Sides.Any(side => GetType(feet + side).Key == Chests.BlockKey);

    private bool IsBuilt(Vector3I feet) =>
        GetType(feet + kind.Height * Vector3I.Up).Key == kind.BlockKey || (kind.BlockKey == RoadKind.Paved.BlockKey && _ground.IsOnBridge(feet));

    /// <summary>The construction site for one part of the road. Null if everything there already exists.</summary>
    /// <param name="onWay">The cells in the middle of the whole road. The other lanes leave a gap where the road goes up or down.</param>
    /// <param name="planned">The cells already planned by other parts of the road. The cells of this part are added to it.</param>
    private ConstructionSite? CreateSite(IEnumerable<Vector3I> part, HashSet<Vector3I> onWay, HashSet<Vector3I> reserved, HashSet<Vector3I> planned)
    {
        List<Vector3I> feet = (from cell in part
                               from lane in kind.Lanes
                               from height in LaneHeights
                               let isDug = _ground.NeedsDigging(cell + lane + height * Vector3I.Up)
                               where height == 0 ? !isDug || _ground.NeedsDigging(cell) : !_ground.NeedsWork(cell + lane + height * Vector3I.Up)
                               select cell + lane + height * Vector3I.Up)
            .Where(cell => _ground.CanPass(cell) && !reserved.Contains(cell) && !IsBuilt(cell) && (onWay.Contains(cell) || !IsNextToStep(cell)) && planned.Add(cell))
            .ToList();
        if (feet.Count == 0)
            return null;
        Dictionary<Vector3I, BlockType> wanted = feet.ToDictionary(cell => cell + kind.Height * Vector3I.Up, _ => kind.Block);
        foreach (Vector3I overWater in feet.Where(_ground.NeedsBridge))
        {
            wanted[overWater + Vector3I.Down] = BlockRegistry.GetByKey(RoadGround.BridgeKey);
        }
        foreach (Vector3I plant in feet.Where(cell => !wanted.ContainsKey(cell) && BlockRegistry.IsPlant(blocks.GetBlock(cell))))
        {
            wanted[plant] = BlockRegistry.GetType(BlockId.Air);
        }
        foreach (Vector3I inHill in feet.Where(_ground.NeedsDigging).SelectMany(cell => new[] { cell, cell + Vector3I.Up }))
        {
            wanted.TryAdd(inHill, BlockRegistry.GetType(BlockId.Air));
        }
        Vector3I origin = wanted.Keys.Aggregate((one, other) => one.Min(other));
        Vector3I last = wanted.Keys.Aggregate((one, other) => one.Max(other));
        return new ConstructionSite(origin, new BuildingDesign(
            kind.Name, kind.BlockKey, last - origin + Vector3I.One, Depth: -kind.Height, wanted.ToDictionary(entry => entry.Key - origin, entry => entry.Value)));

        bool IsNextToStep(Vector3I cell) => HeightsOfStep.Any(height => onWay.Contains(cell + height * Vector3I.Up) || planned.Contains(cell + height * Vector3I.Up));
    }

    private BlockType GetType(Vector3I cell) => BlockRegistry.GetType(blocks.GetBlock(cell));
}
