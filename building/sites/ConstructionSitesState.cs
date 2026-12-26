using System.Collections.Generic;

namespace VoxelTown;

/// <summary>
/// What a save keeps about the construction sites. Each site is saved with its own copy of the design, because
/// the player may delete the original.
/// </summary>
public sealed record ConstructionSitesState(IReadOnlyList<ConstructionSite> Sites);
