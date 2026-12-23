using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>Finds the cheapest way between two cells, at once or a little at a time.</summary>
public class Pathfinder(WalkGrid grid)
{
    /// <summary>In cells. With what each block of distance adds, enough for most ways of about 100 blocks around hills and lakes.</summary>
    private const int MinExplored = 3000;
    private const int ExploredPerBlock = 130;

    /// <param name="maxExplored">In cells. By default, more for a goal far away: a search without a way is slow.</param>
    public PathSearch StartSearch(Vector3I start, Vector3I goal, int? maxExplored = null) => new(grid, start, goal, maxExplored ?? EstimateMaxExplored(start, goal));

    /// <summary>The cells to walk through, without the start. Null if no way was found after exploring that many cells.</summary>
    public IReadOnlyList<Vector3I>? FindPath(Vector3I start, Vector3I goal, int? maxExplored = null)
    {
        PathSearch search = StartSearch(start, goal, maxExplored);
        search.Continue(int.MaxValue);
        return search.Path;
    }

    private static int EstimateMaxExplored(Vector3I start, Vector3I goal) => MinExplored + ExploredPerBlock * (int)start.DistanceTo(goal);
}
