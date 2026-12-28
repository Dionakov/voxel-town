using Godot;

namespace VoxelTown;

[Tool] // DaySky and SunAndMoon run in the editor and read it.
[GlobalClass]
public partial class TimeOfDay : Node
{
    [Signal]
    public delegate void DayChangedEventHandler(int old, int @new);

    public const int DefaultDayLengthSeconds = 45 * 60;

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
    public int DayLengthSeconds { get; set; } = DefaultDayLengthSeconds;
    [Export]
    public double SpeedMultiplier { get; set; } = 1;
    [Export]
    public bool IsFrozen { get; set; }

    public TimeState GetState() => new(Day, DayProgress);

    public void Restore(TimeState state)
    {
        Day = state.Day;
        DayProgress = state.DayProgress;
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

        Advance(delta / DayLengthSeconds * SpeedMultiplier);
    }

    /// <param name="days">How much time to add, in days. It can be a fraction.</param>
    public void Advance(double days)
    {
        DayProgress += days;
        int daysPassed = Mathf.FloorToInt(DayProgress);
        DayProgress -= daysPassed;
        Day += daysPassed;
    }
}
