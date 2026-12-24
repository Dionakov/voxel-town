using System;
using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>
/// One search for the cheapest path between two cells, with the A* algorithm. The search can be spread over
/// several ticks: if there is no path, it explores thousands of cells, which is too slow for one tick.
/// </summary>
public class PathSearch
{
    /// <summary>
    /// The estimated cost of one block on the way to the goal. With the cost of ordinary ground (1), the search would
    /// miss roads beside the direct way. With the lower cost of a road, it would always find the cheapest path, but
    /// explore many more cells. This value is in between.
    /// </summary>
    private const float EstimateRatio = 0.8f;

    public Vector3I Start { get; }
    public bool IsOver { get; private set; }
    /// <summary>The cells to walk through, without the start. Null while the search goes on, and if there is no path.</summary>
    public IReadOnlyList<Vector3I>? Path { get; private set; }

    private readonly WalkGrid _grid;
    private readonly Vector3I _goal;
    private readonly int _maxExplored;
    private readonly Dictionary<Vector3I, Vector3I> _previousCells = [];
    private readonly Dictionary<Vector3I, float> _costs = [];
    private readonly HashSet<Vector3I> _explored = [];
    private readonly PriorityQueue<Vector3I, float> _frontier = new();

    /// <param name="maxExplored">How many cells to explore before giving up.</param>
    public PathSearch(WalkGrid grid, Vector3I start, Vector3I goal, int maxExplored)
    {
        Start = start;
        _grid = grid;
        _goal = goal;
        _maxExplored = maxExplored;
        _costs[start] = 0.0f;
        _frontier.Enqueue(start, EstimateCost(start, goal));
        IsOver = !grid.CanStand(goal);
    }

    /// <summary>Continues the search over at most maxCells cells. Returns how many were explored.</summary>
    public int Continue(int maxCells)
    {
        int exploredBefore = _explored.Count;
        int stopAt = (int)Math.Min((long)exploredBefore + maxCells, _maxExplored);
        while (!IsOver && _explored.Count < stopAt)
        {
            ExploreNext();
        }
        IsOver |= _explored.Count >= _maxExplored;
        return _explored.Count - exploredBefore;
    }

    private void ExploreNext()
    {
        if (!_frontier.TryDequeue(out Vector3I cell, out _))
        {
            IsOver = true;
            return;
        }
        if (cell == _goal)
        {
            Path = BuildPath();
            IsOver = true;
            return;
        }
        // A cell that was reached from two sides is in the queue twice. Skip it the second time.
        if (!_explored.Add(cell))
            return;
        foreach (WalkStep step in _grid.ListSteps(cell))
        {
            float cost = _costs[cell] + step.Cost;
            if (_costs.TryGetValue(step.Cell, out float knownCost) && knownCost <= cost)
                continue;
            _costs[step.Cell] = cost;
            _previousCells[step.Cell] = cell;
            _frontier.Enqueue(step.Cell, cost + EstimateCost(step.Cell, _goal));
        }
    }

    /// <summary>The cost of the direct way, as if the ground was flat and without obstacles.</summary>
    private static float EstimateCost(Vector3I from, Vector3I to)
    {
        Vector3I distance = (to - from).Abs();
        int diagonalSteps = Mathf.Min(distance.X, distance.Z);
        int straightSteps = Mathf.Max(distance.X, distance.Z) - diagonalSteps;
        return EstimateRatio * (diagonalSteps * Mathf.Sqrt2 + straightSteps) + distance.Y * WalkGrid.HeightCost;
    }

    private List<Vector3I> BuildPath()
    {
        List<Vector3I> path = [];
        for (Vector3I cell = _goal; cell != Start; cell = _previousCells[cell])
        {
            path.Add(cell);
        }
        path.Reverse();
        return path;
    }
}
