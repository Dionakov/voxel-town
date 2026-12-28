using Godot;

namespace VoxelTown;

/// <summary>Testing keys that change the time of day: make it pass faster, add an hour, or stop it.</summary>
public partial class DebugTime(TimeOfDay timeOfDay, Messages messages) : Node
{
    private const int SpeedUpRatio = 60;
    private const double Hour = 1.0 / 24;

    public override void _PhysicsProcess(double delta)
    {
        if (!timeOfDay.IsFrozen && Input.IsActionPressed(InputActions.DebugSpeedUpTime))
        {
            // The clock adds the ordinary share of the time by itself.
            timeOfDay.Advance((SpeedUpRatio - 1) * timeOfDay.SpeedMultiplier * delta / timeOfDay.DayLengthSeconds);
        }
    }

    public override void _Input(InputEvent @event)
    {
        if (@event.IsActionPressed(InputActions.DebugSpeedUpTime))
        {
            messages.Say($"Testing: the time of day goes {SpeedUpRatio} times as fast while you hold the key");
        }
        else if (@event.IsActionPressed("debug_advance_time"))
        {
            timeOfDay.Advance(Hour);
            messages.Say("Testing: Skipped one hour");
        }
        else if (@event.IsActionPressed("debug_freeze_time"))
        {
            timeOfDay.IsFrozen = !timeOfDay.IsFrozen;
            messages.Say(timeOfDay.IsFrozen ? "Testing: time has been frozen" : "Testing: time has been unfrozen");
        }
    }
}
