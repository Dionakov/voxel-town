using Godot;

namespace VoxelTown;

/// <summary>Takes some time beside a block.</summary>
/// <param name="seconds">For somebody of ordinary speed.</param>
public class WorkStep(Vector3I target, double seconds, bool isResting = false) : Step
{
    private double _secondsLeft = seconds;

    public override Vector3I? Target => target;
    public override bool IsResting => isResting;

    public override StepResult Tick(Worker worker, double delta)
    {
        _secondsLeft -= delta * (isResting ? 1.0 : worker.WorkSpeed);
        return _secondsLeft > 0.0 ? StepResult.Running : StepResult.Done;
    }
}
