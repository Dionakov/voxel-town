using System.Collections.Generic;

namespace VoxelTown;

/// <summary>What a save keeps about the goods that are marked for sale.</summary>
public sealed record SalesState(IReadOnlyList<string> ItemIds);
