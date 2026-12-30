using Godot;

namespace VoxelTown;

/// <summary>Rests until the villager is well enough to work.</summary>
/// <param name="place">Their bed, or the ground if they have none.</param>
public class RestStep(Vector3I place) : Step
{
    public override Vector3I? Target => place;
    public override bool IsResting => true;

    public override StepResult Tick(Worker worker, double delta) => worker.Health.NeedsRest ? StepResult.Running : StepResult.Done;
}
