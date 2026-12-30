using Godot;

namespace VoxelTown;

/// <summary>Runs after a raccoon and hits it until it is beaten or gone, or until the villager is too weak.</summary>
public class FightStep(Raccoon raccoon) : Step
{
    private const float Reach = 1.6f;
    public const double FistDamage = 4.0;
    private const double SecondsBetweenHits = 1.0;
    /// <summary>The villager stops running after a raccoon that is farther away than this, in blocks.</summary>
    private const float MaxDistance = 24.0f;
    /// <summary>How far the raccoon can move before the villager looks for a new path, in blocks.</summary>
    private const float MaxMove = 1.5f;

    private double _secondsToHit;
    private Vector3I? _start;
    private Vector3I? _goal;

    public Raccoon Raccoon => raccoon;
    public override Vector3I? Target => raccoon.Cell;

    public override StepResult Tick(Worker worker, double delta)
    {
        _secondsToHit -= delta;
        float distance = worker.Position.DistanceTo(raccoon.Position);
        if (!raccoon.IsThreat || worker.Health.NeedsRest || distance > MaxDistance)
            return StepResult.Done;
        if (distance > Reach)
            return Follow(worker);
        worker.Walker.Stop();
        _goal = null;
        if (_secondsToHit <= 0.0)
        {
            _secondsToHit = SecondsBetweenHits;
            raccoon.TakeHit(FistDamage, worker);
        }
        return StepResult.Running;
    }

    private StepResult Follow(Worker worker)
    {
        Walker walker = worker.Walker;
        bool hasStopped = walker.Destination == null;
        if (hasStopped && _goal != null && walker.Cell == _start && walker.Cell != _goal)
        {
            // There is no way to the raccoon.
            worker.OutOfReach.Add(raccoon.Den);
            return StepResult.Done;
        }
        if (hasStopped || _goal is not Vector3I goal || goal.DistanceTo(raccoon.Cell) > MaxMove)
        {
            _start = walker.Cell;
            _goal = raccoon.Cell;
            walker.GoTo(raccoon.Cell);
        }
        return StepResult.Running;
    }
}
