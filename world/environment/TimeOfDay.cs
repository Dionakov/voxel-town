using Godot;

namespace VoxelTown;

[Tool] // DaySky and SunAndMoon run in the editor and read it.
[GlobalClass]
public partial class TimeOfDay : Node, ISavedPart
{
    [Signal]
    public delegate void DayChangedEventHandler(int old, int @new);

    public const int DebugSpeedUpRatio = 60;
    public const double DebugAdvanceTimeDelta = 1.0 / 24;

    [Export]
    public int Day
    {
        get;
        set
        {
            if (value != field)
            {
                EmitSignal(SignalName.DayChanged, field, value);
                field = value;
            }
        }
    } = 1;
    [Export]
    public double DayProgress { get; set; }
    [Export]
    public int DayLengthSeconds { get; set; } = 45 * 60;
    [Export]
    public double SpeedMultiplier { get; set; } = 1;
    [Export]
    public bool IsFrozen { get; set; }

    /// <summary>For the save: plain data.</summary>
    public Godot.Collections.Dictionary ExportData() => new() { ["day"] = Day, ["time_of_day"] = DayProgress };

    public void ImportData(Godot.Collections.Dictionary data)
    {
        Day = data.GetValueOrDefault("day", 1);
        DayProgress = (double)data.GetValueOrDefault("time_of_day", 0.0);
    }

    public string GetFormattedTime()
    {
        double scaledTime = DayProgress * 24;
        int hours = Mathf.FloorToInt(scaledTime);
        int minutes = Mathf.FloorToInt((scaledTime - hours) * 60);
        return $"{hours:D2}:{minutes:D2}";
    }

    public override void _PhysicsProcess(double delta)
    {
        if (IsFrozen || Engine.IsEditorHint())
            return;

        double timeOfDayDelta = delta / DayLengthSeconds * SpeedMultiplier;
        if (Input.IsActionPressed("debug_speed_up_time"))
        {
            timeOfDayDelta *= DebugSpeedUpRatio;
        }
        AdvanceTime(timeOfDayDelta);
    }

    private void AdvanceTime(double timeOfDayDelta)
    {
        DayProgress += timeOfDayDelta;
        int daysPassed = Mathf.FloorToInt(DayProgress);
        DayProgress -= daysPassed;
        Day += daysPassed;
    }

    public override void _Input(InputEvent @event)
    {
        if (@event.IsActionPressed("debug_advance_time"))
        {
            AdvanceTime(DebugAdvanceTimeDelta);
        }
        if (@event.IsActionPressed("debug_freeze_time"))
        {
            IsFrozen = !IsFrozen;
        }
    }
}
