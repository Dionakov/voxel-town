namespace VoxelTown;

/// <summary>What a save keeps about the time of day.</summary>
/// <param name="DayProgress">From 0 to 1, where both are midnight.</param>
public sealed record TimeState(int Day, double DayProgress)
{
    public Godot.Collections.Dictionary Export() => new() { ["day"] = Day, ["time_of_day"] = DayProgress };

    public static TimeState Import(Godot.Collections.Dictionary data) =>
        new(data.GetValueOrDefault("day", 1), data.GetValueOrDefault("time_of_day", 0.0));
}
