using Godot;

namespace VoxelTown;

public enum StepResult
{
    Running,
    Done,
    Failed,
}

/// <summary>One action that takes time, such as walking, waiting or digging. An errand is a series of steps.</summary>
public abstract class Step
{
    /// <summary>The block to look at during the step. Null while walking.</summary>
    public virtual Vector3I? Target => null;

    public virtual bool IsResting => false;

    public abstract StepResult Tick(Worker worker, double delta);
}
