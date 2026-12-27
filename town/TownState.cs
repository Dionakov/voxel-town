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
    OrdersState Orders,
    SalesState Sales,
    HistoryState History,
    PrioritiesState Priorities);
