using System.Collections.Generic;

namespace VoxelTown;

/// <summary>What a save keeps about the player's designs.</summary>
public sealed record DesignBookState(IReadOnlyList<BuildingDesign> Designs);
