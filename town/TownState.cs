using Godot;

namespace VoxelTown;

/// <summary>What a save keeps about a town.</summary>
public sealed record TownState(
    TradeState Trade,
    ChestsState Chests,
    GoalsState Goals,
    ConstructionSitesState Sites,
    ProductionState Production,
    ArrivalsState Arrivals,
    MinecartsState Minecarts,
    SalesState Sales,
    HistoryState History,
    PrioritiesState Priorities,
    Vector3I? PlayerBed);
