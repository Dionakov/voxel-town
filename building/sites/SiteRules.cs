using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Where a design can be built.</summary>
public class SiteRules(IBlockSpace blocks)
{
    /// <summary>What is wrong with that place. Null if it will do.</summary>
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
            if (current != wanted && IsMadeByPeople(cell, current))
                return $"Something you built is in the way: {current.Name}";
        }
        if (site.IsFinished(blocks.GetBlock))
            return "It's already built";
        return HasGroundUnder(site) ? null : "There is no ground under it";
    }

    /// <summary>A road can pass close to a building, so only its own cells count.</summary>
    private static bool IsInTheWay(ConstructionSite one, ConstructionSite other) =>
        Overlap(one.Box, other.Box) && (!(one.IsRoad || other.IsRoad) || one.Cells.Any(entry => other.Find(entry.Key) != null));

    private static bool Overlap(BlockBox one, BlockBox other)
    {
        Vector3I first = one.First.Max(other.First);
        return first == first.Clamp(one.First, one.Last) && first == first.Clamp(other.First, other.Last);
    }

    private bool IsMadeByPeople(Vector3I cell, BlockType current) =>
        current.Id != BlockId.Air && current.Ground == GroundKind.None && !current.IsTreePart && blocks.IsEdited(cell);

    /// <summary>Half of it is enough: a corner can hang over a slope.</summary>
    private bool HasGroundUnder(ConstructionSite site)
    {
        Vector3I below = site.Origin + Vector3I.Down;
        BlockBox layer = new(below, site.Box.Last with { Y = below.Y });
        return layer.Cells.Count(cell => GetType(cell).IsSolid) * 2 >= layer.Size.X * layer.Size.Z;
    }

    private BlockType GetType(Vector3I cell) => BlockRegistry.GetType(blocks.GetBlock(cell));
}
