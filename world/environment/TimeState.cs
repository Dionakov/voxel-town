namespace VoxelTown;

/// <summary>What a save keeps about the time of day.</summary>
/// <param name="DayProgress">From 0 to 1, where both are midnight.</param>
public sealed record TimeState(int Day, double DayProgress);
