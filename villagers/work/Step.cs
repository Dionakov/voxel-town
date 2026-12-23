using Godot;

namespace VoxelTown;

public enum StepResult
{
    Running,
    Done,
    Failed,
}

/// <summary>One thing a villager does for a while: walk, wait, dig. An errand is a list of them.</summary>
public abstract class Step
{
    /// <summary>What to look at meanwhile. Null while walking.</summary>
    public virtual Vector3I? Target => null;

    public virtual bool IsResting => false;

    public abstract StepResult Tick(Worker worker, double delta);
}
