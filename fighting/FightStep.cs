using Godot;

namespace VoxelTown;

/// <summary>Runs after a raccoon and hits it until it is beaten or gone, or until the villager is too weak.</summary>
public class FightStep(Raccoon raccoon) : Step
{
    private const float Reach = 1.6f;
    private const double FistDamage = 4.0;
    private const double SecondsBetweenHits = 1.0;
    /// <summary>The villager stops running after a raccoon that is farther away than this, in blocks.</summary>
    private const float MaxDistance = 24.0f;

    private double _secondsToHit;
    private Chase? _chase;

    public Raccoon Raccoon => raccoon;
    public override Vector3I? Target => raccoon.Cell;

    /// <param name="held">The item in the hand. Anything but a weapon is no better than a fist.</param>
    public static double GetDamage(ItemDefinition? held) => held is { Damage: > 0.0 } weapon ? weapon.Damage : FistDamage;

    public override StepResult Tick(Worker worker, double delta)
    {
        _secondsToHit -= delta;
        // A raccoon that is gone no longer has a position.
        if (!raccoon.IsThreat || worker.Health.NeedsRest)
            return StepResult.Done;
        float distance = worker.Position.DistanceTo(raccoon.Position);
        if (distance > MaxDistance)
            return StepResult.Done;
        _chase ??= new Chase(worker.Walker);
        if (distance > Reach)
        {
            if (_chase.Follow(raccoon.Cell))
                return StepResult.Running;
            worker.OutOfReach.Add(raccoon.Den);
            return StepResult.Done;
        }
        _chase.Stop();
        if (_secondsToHit <= 0.0)
        {
            _secondsToHit = SecondsBetweenHits;
            raccoon.TakeHit(GetDamage(worker.Weapon), worker);
        }
        return StepResult.Running;
    }
}
