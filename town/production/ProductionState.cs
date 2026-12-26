using System.Collections.Generic;

namespace VoxelTown;

/// <summary>What a save keeps about the production of the last day.</summary>
/// <param name="Hours">The current hour is first, the oldest one is last.</param>
public sealed record ProductionState(double SecondsInHour, IReadOnlyList<SavedHour> Hours);
