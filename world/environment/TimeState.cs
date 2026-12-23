namespace VoxelTown;

/// <summary>What a save keeps about the time.</summary>
/// <param name="DayProgress">0 to 1, from midnight to midnight.</param>
public sealed record TimeState(int Day, double DayProgress)
{
    public Godot.Collections.Dictionary Export() => new() { ["day"] = Day, ["time_of_day"] = DayProgress };

    public static TimeState Import(Godot.Collections.Dictionary data) =>
        new(data.GetValueOrDefault("day", 1), data.GetValueOrDefault("time_of_day", 0.0));
}
