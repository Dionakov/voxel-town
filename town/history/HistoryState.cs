using System.Collections.Generic;

namespace VoxelTown;

/// <summary>What a save keeps about the past days of a town.</summary>
/// <param name="Days">From the oldest day to the latest one.</param>
public sealed record HistoryState(double SecondsInDay, IReadOnlyList<TownDay> Days);
