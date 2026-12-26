using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>What a save keeps about a town that pioneers founded.</summary>
public sealed record NewTownState(Vector3I Flag, VillagersState Villagers, TownState Town);

/// <summary>What a save keeps about every town except the first one, and about the goods that travel between towns.</summary>
public sealed record NewTownsState(IReadOnlyList<NewTownState> Towns, ShipmentsState Shipments);
