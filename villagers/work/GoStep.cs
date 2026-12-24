using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>Walks to one of the given cells: the first one that can be reached.</summary>
/// <param name="block">The block that the villager wants to reach from these cells.</param>
public class GoStep(Vector3I block, IEnumerable<Vector3I> cells) : Step
{
    /// <summary>How many cells to try. The number is small because a search that finds no path is slow.</summary>
    private const int MaxTries = 2;

    public Vector3I Block => block;

    private readonly Queue<Vector3I> _cells = new(cells);
    private Vector3I? _goal;
    private int _tries;

    public override StepResult Tick(Worker worker, double delta)
    {
        if (_goal == worker.Walker.Cell && worker.Walker.Destination == null)
            return StepResult.Done;
        if (_goal != null && worker.Walker.Destination != null)
            return StepResult.Running;
        if (_tries == MaxTries || !_cells.TryDequeue(out Vector3I cell))
            return StepResult.Failed;
        _tries += 1;
        _goal = cell;
        worker.Walker.GoTo(cell);
        return StepResult.Running;
    }
}
