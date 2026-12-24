using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Finds where a road can go, and cuts it into construction sites for the builders.</summary>
public class RoadPlanner(RoadKind kind, IBlockSpace blocks, WalkGrid grid)
{
    /// <summary>In blocks of road. Short ones are saved and built faster.</summary>
    public const int PartLength = 24;
    /// <summary>Enough for a few hundred blocks around some hills and lakes.</summary>
    private const int MaxCells = 40000;
    /// <summary>For each block up or down.</summary>
    private const float HeightCost = 2.0f;
    /// <summary>For each block over water.</summary>
    private const float BridgeCost = 5.0f;
    /// <summary>For each block through a hill.</summary>
    private const float TunnelCost = 6.0f;
    /// <summary>For each block beside a chest, if the road keeps away from them.</summary>
    private const float ChestCost = 30.0f;
    /// <summary>A road that is there already is used again.</summary>
    private const float BuiltCost = 0.5f;
    /// <summary>More than a block really costs: a long road is found much faster, and may miss a slightly better way.</summary>
    private const float EstimatedCost = 1.1f;
    /// <summary>Sideways from the click: enough to get out of a house.</summary>
    private const int MaxDistanceToEnd = 10;
    /// <summary>Down from the click, which may be on a roof.</summary>
    private const int MaxDepthOfEnd = 12;
    private static readonly Vector3I[] Sides = [Vector3I.Right, Vector3I.Left, Vector3I.Back, Vector3I.Forward];

    /// <summary>Digging there would take the ground or the roof away.</summary>
    private static readonly int[] HeightsOfStep = [-2, -1, 1, 2];

    private static readonly Vector3I[] Moves =
        (from direction in Sides
         from height in new[] { 0, 1, -1 }
         select direction + height * Vector3I.Up).ToArray();

    private readonly RoadGround _ground = new(kind, blocks, grid);

    /// <summary>Empty when it's all there already. Null when there's no way.</summary>
    /// <param name="from">The ground at one end, or something that stands there: then the road starts beside it, or outside for a house.</param>
    /// <param name="to">The same for the other end.</param>
    /// <param name="sites">What is to be built already. The road goes around it, and joins roads of its kind.</param>
    public IReadOnlyList<ConstructionSite>? Plan(Vector3I from, Vector3I to, IReadOnlyCollection<ConstructionSite> sites)
    {
        HashSet<Vector3I> planned = ListCells(sites.Where(IsSameKind)).Select(cell => cell - kind.Height * Vector3I.Up).ToHashSet();
        List<Vector3I> buildings = ListCells(sites.Where(site => !site.IsRoad)).ToList();
        // Roads and rails can cross, but only one of them can clear a plant away.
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

    /// <summary>A step up is fine too, but not for rails that lead to a chest: a minecart only unloads at its own height.</summary>
    private IEnumerable<Vector3I> ListBeside(Vector3I clicked) => Sides
        .Concat(IsChestForRails(clicked) ? [] : Sides.Select(side => side + Vector3I.Up))
        .Select(side => clicked + side);

    /// <summary>For a click on a house: the ground around it, the nearest first.</summary>
    private IEnumerable<Vector3I> ListAround(Vector3I clicked) => IsChestForRails(clicked)
        ? []
        : from x in Enumerable.Range(-MaxDistanceToEnd, 2 * MaxDistanceToEnd + 1)
          from z in Enumerable.Range(-MaxDistanceToEnd, 2 * MaxDistanceToEnd + 1)
          orderby x * x + z * z
          from depth in Enumerable.Range(0, MaxDepthOfEnd + 1)
          select clicked + new Vector3I(x, 1 - depth, z);

    private bool IsChestForRails(Vector3I clicked) => kind == RoadKind.Railway && GetType(clicked).Key == Chests.BlockKey;

    private static IEnumerable<Vector3I> ListCells(IEnumerable<ConstructionSite> sites) => sites.SelectMany(site => site.Cells).Select(entry => entry.Key);

    /// <summary>For the feet, first to last.</summary>
    private List<Vector3I>? FindWay(Vector3I from, Vector3I to, Func<Vector3I, bool> canPass, HashSet<Vector3I> planned)
    {
        Dictionary<Vector3I, float> costs = new() { [from] = 0.0f };
        Dictionary<Vector3I, Vector3I> previous = [];
        // Each cell is reached from many sides. Null where the road can't pass.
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
        GetType(feet + kind.Height * Vector3I.Up).Key == kind.BlockKey || (kind == RoadKind.Paved && _ground.IsOnBridge(feet));

    /// <summary>Null if it's all there already.</summary>
    /// <param name="onWay">The middle of the whole road. The lanes beside it make room where it goes up or down.</param>
    /// <param name="planned">What other parts build. It gets what this one does.</param>
    private ConstructionSite? CreateSite(IEnumerable<Vector3I> part, HashSet<Vector3I> onWay, HashSet<Vector3I> reserved, HashSet<Vector3I> planned)
    {
        List<Vector3I> feet = (from cell in part from lane in kind.Lanes where !_ground.NeedsDigging(cell + lane) || _ground.NeedsDigging(cell) select cell + lane)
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
