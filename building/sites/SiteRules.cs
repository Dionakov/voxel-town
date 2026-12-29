using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Checks whether a design can be built at a place.</summary>
public class SiteRules(IBlockSpace blocks)
{
    /// <summary>Why the site can't be built there. Null if it can.</summary>
    public string? ExplainProblem(ConstructionSite site, IEnumerable<ConstructionSite> others)
    {
        if (!blocks.IsLoaded(site.Box.First) || !blocks.IsLoaded(site.Box.Last))
            return "Too far away";
        if (others.Any(other => IsInTheWay(site, other)))
            return "Another building is planned there";
        foreach ((Vector3I cell, BlockType wanted) in site.Cells)
        {
            BlockType current = GetType(cell);
            if (BlockRegistry.IsNodePart(current.Id))
                return "A resource node is in the way";
            if (current.Shape == BlockShape.Liquid)
                return "There is water in the way";
            if (!ConstructionSite.IsAsWanted(current, wanted) && IsMadeByPeople(cell, current))
                return $"Something you built is in the way: {current.Name}";
        }
        if (site.IsFinished(blocks.GetBlock))
            return "It's already built";
        return HasGroundUnder(site) ? null : "There is no ground under it";
    }

    /// <summary>
    /// Whether the two sites use a common cell. Their boxes may overlap, because one building can go around another.
    /// </summary>
    private static bool IsInTheWay(ConstructionSite one, ConstructionSite other) =>
        Overlap(one.Box, other.Box) && one.Cells.Any(entry => other.Find(entry.Key) != null);

    private static bool Overlap(BlockBox one, BlockBox other)
    {
        Vector3I first = one.First.Max(other.First);
        return first == first.Clamp(one.First, one.Last) && first == first.Clamp(other.First, other.Last);
    }

    private bool IsMadeByPeople(Vector3I cell, BlockType current) =>
        current.Id != BlockId.Air && current.Ground == GroundKind.None && !current.IsTreePart && blocks.IsEdited(cell);

    /// <summary>
    /// Whether at least half of the lowest blocks have solid ground below them. The others can hang over a slope.
    /// </summary>
    private bool HasGroundUnder(ConstructionSite site)
    {
        List<Vector3I> lowest = site.Cells.Where(entry => entry.Key.Y == site.Origin.Y).Select(entry => entry.Key).ToList();
        return lowest.Count(cell => GetType(cell + Vector3I.Down).IsSolid) * 2 >= lowest.Count;
    }

    private BlockType GetType(Vector3I cell) => BlockRegistry.GetType(blocks.GetBlock(cell));
}
