using System;
using Godot;

namespace VoxelTown;

/// <summary>What a save keeps about the town. A part is null when the save doesn't have it.</summary>
public sealed record TownState(TradeState? Trade = null, ChestsState? Chests = null, GoalsState? Goals = null, ConstructionSitesState? Sites = null, ProductionState? Production = null, ArrivalsState? Arrivals = null, MinecartsState? Minecarts = null, OrdersState? Orders = null, SalesState? Sales = null, HistoryState? History = null, PrioritiesState? Priorities = null)
{
    private const string TradeKey = "trade";
    private const string ChestsKey = "chests";
    private const string GoalsKey = "stock_goals";
    private const string SitesKey = "sites";
    private const string ProductionKey = "production";
    private const string ArrivalsKey = "arrivals";
    private const string MinecartsKey = "minecarts";
    private const string OrdersKey = "orders";
    private const string SalesKey = "sales";
    private const string HistoryKey = "history";
    private const string PrioritiesKey = "priorities";

    public Godot.Collections.Dictionary Export()
    {
        Godot.Collections.Dictionary data = [];
        AddSection(TradeKey, Trade?.Export());
        AddSection(ChestsKey, Chests?.Export());
        AddSection(GoalsKey, Goals?.Export());
        AddSection(SitesKey, Sites?.Export());
        AddSection(ProductionKey, Production?.Export());
        AddSection(ArrivalsKey, Arrivals?.Export());
        AddSection(MinecartsKey, Minecarts?.Export());
        AddSection(OrdersKey, Orders?.Export());
        AddSection(SalesKey, Sales?.Export());
        AddSection(HistoryKey, History?.Export());
        AddSection(PrioritiesKey, Priorities?.Export());
        return data;

        void AddSection(string key, Godot.Collections.Dictionary? section)
        {
            if (section != null)
            {
                data[key] = section;
            }
        }
    }

    public static TownState Import(Godot.Collections.Dictionary data)
    {
        return new TownState(
            ImportSection(TradeKey, TradeState.Import),
            ImportSection(ChestsKey, ChestsState.Import),
            ImportSection(GoalsKey, GoalsState.Import),
            ImportSection(SitesKey, ConstructionSitesState.Import),
            ImportSection(ProductionKey, ProductionState.Import),
            ImportSection(ArrivalsKey, ArrivalsState.Import),
            ImportSection(MinecartsKey, MinecartsState.Import),
            ImportSection(OrdersKey, OrdersState.Import),
            ImportSection(SalesKey, SalesState.Import),
            ImportSection(HistoryKey, HistoryState.Import),
            ImportSection(PrioritiesKey, PrioritiesState.Import));

        T? ImportSection<T>(string key, Func<Godot.Collections.Dictionary, T> import) where T : class =>
            data.GetValueOrDefault(key).Obj is Godot.Collections.Dictionary section ? import(section) : null;
    }
}
