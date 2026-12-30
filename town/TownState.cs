using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>What a save keeps about a town.</summary>
/// <param name="Graves">What is written on each gravestone. Null in worlds from before villagers could die.</param>
public sealed record TownState(
    ChestsState Chests,
    GoalsState Goals,
    ConstructionSitesState Sites,
    ProductionState Production,
    ArrivalsState Arrivals,
    MinecartsState Minecarts,
    HistoryState History,
    PrioritiesState Priorities,
    Vector3I? PlayerBed,
    IReadOnlyDictionary<Vector3I, string>? Graves = null);
