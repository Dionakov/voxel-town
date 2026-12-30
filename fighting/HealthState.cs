namespace VoxelTown;

/// <inheritdoc cref="Health"/>
public sealed record HealthState(double Points, bool NeedsRest, double SecondsLeft);
