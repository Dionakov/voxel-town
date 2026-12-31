using System.Collections.Generic;

namespace VoxelTown;

/// <summary>What a save keeps about the settlers who don't live in the town yet.</summary>
/// <param name="Met">Those who are in their ruin.</param>
/// <param name="Hired">The trait ids of those who got their goods and wait for a free bed.</param>
public sealed record SettlersState(VillagersState Met, IReadOnlyList<string> Hired);
