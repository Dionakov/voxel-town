using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>Finds the cheapest path between two cells, in one call or over several ticks.</summary>
public class Pathfinder(WalkGrid grid)
{
    /// <summary>
    /// The smallest limit, in cells. The limit grows with the distance, enough for most paths of about 100
    /// blocks around hills and lakes.
    /// </summary>
    private const int MinExplored = 3000;
    private const int ExploredPerBlock = 130;

    /// <param name="maxExplored">How many cells to explore before giving up. By default, the limit grows with the distance to the goal.</param>
    public PathSearch StartSearch(Vector3I start, Vector3I goal, int? maxExplored = null) => new(grid, start, goal, maxExplored ?? EstimateMaxExplored(start, goal));

    /// <summary>The cells to walk through, without the start. Null if no path was found within maxExplored cells.</summary>
    public IReadOnlyList<Vector3I>? FindPath(Vector3I start, Vector3I goal, int? maxExplored = null)
    {
        PathSearch search = StartSearch(start, goal, maxExplored);
        search.Continue(int.MaxValue);
        return search.Path;
    }

    private static int EstimateMaxExplored(Vector3I start, Vector3I goal) => MinExplored + ExploredPerBlock * (int)start.DistanceTo(goal);
}
