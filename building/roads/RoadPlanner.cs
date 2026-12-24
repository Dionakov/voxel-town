using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Finds where a paved road can go, and cuts it into construction sites for the builders.</summary>
public class RoadPlanner(IBlockSpace blocks, WalkGrid grid)
{
    /// <summary>The block a road is made of.</summary>
    public static readonly StringName PavingKey = "paving";
    /// <summary>In blocks of road. Short ones are saved and built faster.</summary>
    public const int PartLength = 24;
    /// <summary>Enough for a few hundred blocks around some hills and lakes.</summary>
    private const int MaxCells = 40000;
    /// <summary>For each block up or down.</summary>
    private const float HeightCost = 2.0f;
    /// <summary>A road that is there already is used again.</summary>
    private const float PavedCost = 0.5f;
    /// <summary>More than a block really costs: a long road is found much faster, and may miss a slightly better way.</summary>
    private const float EstimatedCost = 1.1f;
    /// <summary>The road is 2 blocks wide.</summary>
    private static readonly Vector3I[] Width = [new(0, 0, 0), new(1, 0, 0), new(0, 0, 1), new(1, 0, 1)];

    private static readonly Vector3I[] Moves =
        (from direction in new[] { Vector3I.Right, Vector3I.Left, Vector3I.Back, Vector3I.Forward }
         from height in new[] { 0, 1, -1 }
         select direction + height * Vector3I.Up).ToArray();

    /// <summary>Empty when it's all paved already. Null when there's no way, or only through water.</summary>
    /// <param name="from">The ground at one end.</param>
    /// <param name="to">The ground at the other end.</param>
    /// <param name="sites">What is to be built already. The road goes around buildings, and joins other roads.</param>
    public IReadOnlyList<ConstructionSite>? Plan(Vector3I from, Vector3I to, IReadOnlyCollection<ConstructionSite> sites)
    {
        HashSet<Vector3I> planned = ListFeet(sites.Where(site => site.IsRoad));
        HashSet<Vector3I> reserved = ListFeet(sites.Where(site => !site.IsRoad));
        if (FindWay(from + Vector3I.Up, to + Vector3I.Up, cell => CanPave(cell) && !reserved.Contains(cell), planned) is not List<Vector3I> way)
            return null;
        List<Vector3I> toPave = way.Where(cell => !IsPaved(cell) && !planned.Contains(cell)).ToList();
        return toPave.Chunk(PartLength).Select(part => CreateSite(part, reserved, planned)).OfType<ConstructionSite>().ToList();
    }

    /// <summary>Above every cell of the sites.</summary>
    private static HashSet<Vector3I> ListFeet(IEnumerable<ConstructionSite> sites) =>
        sites.SelectMany(site => site.Cells).Select(entry => entry.Key + Vector3I.Up).ToHashSet();

    /// <summary>For the feet, first to last.</summary>
    private List<Vector3I>? FindWay(Vector3I from, Vector3I to, Func<Vector3I, bool> canPass, HashSet<Vector3I> planned)
    {
        if (!canPass(from) || !canPass(to))
            return null;
        Dictionary<Vector3I, float> costs = new() { [from] = 0.0f };
        Dictionary<Vector3I, Vector3I> previous = [];
        PriorityQueue<Vector3I, float> toExplore = new([(from, 0.0f)]);
        while (toExplore.TryDequeue(out Vector3I cell, out _) && costs.Count < MaxCells)
        {
            if (cell == to)
                return FollowBack(previous, to);
            foreach (Vector3I next in Moves.Select(move => cell + move).Where(canPass))
            {
                float cost = costs[cell] + (IsPaved(next) || planned.Contains(next) ? PavedCost : 1.0f) + HeightCost * Math.Abs(next.Y - cell.Y);
                bool isBetter = cost < costs.GetValueOrDefault(next, float.PositiveInfinity);
                if (isBetter && grid.CanStep(cell, next) && grid.CanStep(next, cell))
                {
                    costs[next] = cost;
                    previous[next] = cell;
                    toExplore.Enqueue(next, cost + EstimatedCost * (Math.Abs(to.X - next.X) + Math.Abs(to.Z - next.Z)));
                }
            }
        }
        return null;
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

    /// <param name="feet">Above the ground to pave.</param>
    private bool CanPave(Vector3I feet) =>
        blocks.IsLoaded(feet) && grid.CanStand(feet) && !grid.IsWater(feet) && !GetType(feet).IsFixture
        && !IsPlanted(feet) && (IsPaved(feet) || GetType(feet + Vector3I.Down).Ground != GroundKind.None);

    /// <summary>A field, or a tree to come.</summary>
    private bool IsPlanted(Vector3I feet) => blocks.IsEdited(feet) && blocks.GetBlock(feet) != BlockId.Air;

    private bool IsPaved(Vector3I feet) => GetType(feet + Vector3I.Down).Key == PavingKey;

    /// <summary>Null if it's all paved already.</summary>
    /// <param name="planned">What other parts pave. It gets what this one does.</param>
    private ConstructionSite? CreateSite(IEnumerable<Vector3I> part, HashSet<Vector3I> reserved, HashSet<Vector3I> planned)
    {
        List<Vector3I> feet = (from cell in part from side in Width select cell + side)
            .Where(cell => CanPave(cell) && !reserved.Contains(cell) && !IsPaved(cell) && planned.Add(cell))
            .ToList();
        if (feet.Count == 0)
            return null;
        Dictionary<Vector3I, BlockType> wanted = feet.ToDictionary(cell => cell + Vector3I.Down, _ => BlockRegistry.GetByKey(PavingKey));
        foreach (Vector3I plant in feet.Where(cell => blocks.GetBlock(cell) != BlockId.Air))
        {
            wanted[plant] = BlockRegistry.GetType(BlockId.Air);
        }
        Vector3I origin = wanted.Keys.Aggregate((one, other) => one.Min(other));
        Vector3I last = wanted.Keys.Aggregate((one, other) => one.Max(other));
        return new ConstructionSite(origin, new BuildingDesign(
            "Road", PavingKey, last - origin + Vector3I.One, Depth: 1, wanted.ToDictionary(entry => entry.Key - origin, entry => entry.Value)));
    }

    private BlockType GetType(Vector3I cell) => BlockRegistry.GetType(blocks.GetBlock(cell));
}
