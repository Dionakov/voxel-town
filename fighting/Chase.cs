using Godot;

namespace VoxelTown;

/// <summary>Leads a walker to a target that moves.</summary>
public class Chase(Walker walker)
{
    /// <summary>How far the target can move before the walker looks for a new path, in blocks.</summary>
    private const float MaxMove = 1.5f;

    private Vector3I? _start;
    private Vector3I? _goal;

    /// <summary>Call it at every tick. Returns false if there is no way to the target.</summary>
    public bool Follow(Vector3I target)
    {
        bool hasStopped = walker.Destination == null;
        if (hasStopped && _goal != null && walker.Cell == _start && walker.Cell != _goal)
            return false;
        if (hasStopped || _goal is not Vector3I goal || goal.DistanceTo(target) > MaxMove)
        {
            _start = walker.Cell;
            _goal = target;
            walker.GoTo(target);
        }
        return true;
    }

    /// <summary>Stands still, close enough to the target.</summary>
    public void Stop()
    {
        walker.Stop();
        _goal = null;
    }
}
