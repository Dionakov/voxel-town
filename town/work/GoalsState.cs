using System.Collections.Generic;

namespace VoxelTown;

/// <summary>The stock goals that the player chose, by the id of their task.</summary>
public sealed record GoalsState(IReadOnlyDictionary<string, int> Goals);
