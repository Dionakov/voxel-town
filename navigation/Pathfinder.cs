using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>Finds the cheapest way between two cells, with the A* algorithm.</summary>
public class Pathfinder(WalkGrid grid)
{
    /// <summary>In cells. Enough for most ways of about 50 blocks.</summary>
    public const int DefaultMaxExplored = 4000;

    /// <summary>The cells to walk through, without the start. Null if no way was found after exploring that many cells.</summary>
    public IReadOnlyList<Vector3I>? FindPath(Vector3I start, Vector3I goal, int maxExplored = DefaultMaxExplored)
    {
        if (!grid.CanStand(goal))
            return null;
        Dictionary<Vector3I, Vector3I> previousCells = [];
        Dictionary<Vector3I, float> costs = new() { [start] = 0.0f };
        HashSet<Vector3I> explored = [];
        PriorityQueue<Vector3I, float> frontier = new();
        frontier.Enqueue(start, EstimateCost(start, goal));

        while (explored.Count < maxExplored && frontier.TryDequeue(out Vector3I cell, out _))
        {
            if (cell == goal)
                return BuildPath(previousCells, start, goal);
            // A cell reached twice is in the queue twice.
            if (!explored.Add(cell))
                continue;
            foreach (WalkStep step in grid.ListSteps(cell))
            {
                float cost = costs[cell] + step.Cost;
                if (costs.TryGetValue(step.Cell, out float knownCost) && knownCost <= cost)
                    continue;
                costs[step.Cell] = cost;
                previousCells[step.Cell] = cell;
                frontier.Enqueue(step.Cell, cost + EstimateCost(step.Cell, goal));
            }
        }
        return null;
    }

    /// <summary>The cost on flat ground without obstacles. Never more than the real cost, or paths would not be the cheapest.</summary>
    private static float EstimateCost(Vector3I from, Vector3I to)
    {
        Vector3I distance = (to - from).Abs();
        int diagonalSteps = Mathf.Min(distance.X, distance.Z);
        int straightSteps = Mathf.Max(distance.X, distance.Z) - diagonalSteps;
        return diagonalSteps * Mathf.Sqrt2 + straightSteps + distance.Y * WalkGrid.HeightCost;
    }

    private static List<Vector3I> BuildPath(Dictionary<Vector3I, Vector3I> previousCells, Vector3I start, Vector3I goal)
    {
        List<Vector3I> path = [];
        for (Vector3I cell = goal; cell != start; cell = previousCells[cell])
        {
            path.Add(cell);
        }
        path.Reverse();
        return path;
    }
}
