using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>Finds the cheapest way between two cells, at once or a little at a time.</summary>
public class Pathfinder(WalkGrid grid)
{
    /// <summary>In cells. Enough for most ways of about 50 blocks.</summary>
    public const int DefaultMaxExplored = 4000;

    public PathSearch StartSearch(Vector3I start, Vector3I goal, int maxExplored = DefaultMaxExplored) => new(grid, start, goal, maxExplored);

    /// <summary>The cells to walk through, without the start. Null if no way was found after exploring that many cells.</summary>
    public IReadOnlyList<Vector3I>? FindPath(Vector3I start, Vector3I goal, int maxExplored = DefaultMaxExplored)
    {
        PathSearch search = StartSearch(start, goal, maxExplored);
        search.Continue(maxExplored);
        return search.Path;
    }
}
