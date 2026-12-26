namespace VoxelTown;

/// <summary>What a save keeps about a town. A part is null if the save doesn't contain it.</summary>
public sealed record TownState(TradeState? Trade = null, ChestsState? Chests = null, GoalsState? Goals = null, ConstructionSitesState? Sites = null, ProductionState? Production = null, ArrivalsState? Arrivals = null, MinecartsState? Minecarts = null, OrdersState? Orders = null, SalesState? Sales = null, HistoryState? History = null, PrioritiesState? Priorities = null);
