using System.Collections.Generic;

namespace VoxelTown;

/// <summary>
/// What a save keeps about the orders that the player chose for groups: lists of
/// duty ids, by crew id or job name.
/// </summary>
public sealed record PrioritiesState(IReadOnlyDictionary<string, IReadOnlyList<string>> GroupOrders);
