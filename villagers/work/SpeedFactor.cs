namespace VoxelTown;

/// <summary>One thing that makes somebody work faster or slower.</summary>
/// <param name="Ratio">1 changes nothing, 2 is twice as fast.</param>
public sealed record SpeedFactor(string Name, double Ratio);
