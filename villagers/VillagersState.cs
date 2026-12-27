using System.Collections.Generic;

namespace VoxelTown;

/// <summary>What a save keeps about the villagers.</summary>
public sealed record VillagersState(IReadOnlyList<VillagerState> Villagers);
