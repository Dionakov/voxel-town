using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Sends what a town ordered from the town that has the most of it. Both need a Trade Spot. Like distant
/// towns, the trips are only counted, not shown.
/// </summary>
public class Shipments(Towns towns, ItemCatalog items)
{
    public const int MaxCount = 40;
    /// <summary>In blocks per second, in a straight line: as fast as people walk.</summary>
    public const double Speed = WalkerSpeeds.DefaultWalk;
    /// <summary>Of its own stock goal: a town never sends the rest.</summary>
    private const double KeptShare = 0.5;
    private const double SecondsBetweenChecks = 5.0;
    private const string TradeCounterKey = "trade_counter";

    private readonly List<Shipment> _shipments = [];
    private double _secondsToCheck;

    public IReadOnlyList<Shipment> All => _shipments;
    /// <summary>How many goods arrived since the first shipment.</summary>
    public int DeliveredCount { get; private set; }

    public static Vector3I? FindTradeSpot(Town town) => town.Buildings.ListValid(TradeCounterKey).Cast<Vector3I?>().FirstOrDefault();

    /// <summary>What a town can do without.</summary>
    public static int CountSpare(Town town, ItemDefinition item)
    {
        int kept = Math.Max((int)(town.Goals.GetGoal(item) * KeptShare), town.Orders.Get(item));
        return Math.Max(town.Chests.CountOf(item) - kept, 0);
    }

    public int CountUnderway(Town to, ItemDefinition item) =>
        _shipments.Where(shipment => shipment.To == to && shipment.Item == item).Sum(shipment => shipment.Count);

    public void Tick(double delta)
    {
        foreach (Shipment shipment in _shipments)
        {
            DeliveredCount += shipment.Tick(delta);
        }
        _shipments.RemoveAll(shipment => shipment.Count == 0);
        _secondsToCheck -= delta;
        if (_secondsToCheck <= 0.0)
        {
            _secondsToCheck = SecondsBetweenChecks;
            SendOrders();
        }
    }

    private void SendOrders()
    {
        if (towns.All.Count < 2)
            return;
        foreach (Town town in towns.All)
        {
            // One trip at a time for each kind of goods.
            foreach ((ItemDefinition item, int wanted) in town.Orders.All.Where(order => CountUnderway(town, order.Key) == 0))
            {
                Send(town, item, Math.Min(wanted - town.Chests.CountOf(item), MaxCount));
            }
        }
    }

    private void Send(Town to, ItemDefinition item, int count)
    {
        if (count <= 0 || FindTradeSpot(to) is not Vector3I end)
            return;
        Town? from = towns.All
            .Where(town => town != to && CountSpare(town, item) > 0 && FindTradeSpot(town) != null)
            .MaxBy(town => CountSpare(town, item));
        if (from == null)
            return;
        int sent = from.Chests.Take(item, Math.Min(count, CountSpare(from, item)));
        _shipments.Add(new Shipment(to, item, sent, end.DistanceTo(FindTradeSpot(from)!.Value) / Speed));
    }

    public ShipmentsState GetState() => new(DeliveredCount, _shipments
        .Select(shipment => new ShipmentState(IndexOf(shipment.To), new SavedStack(shipment.Item.Id, shipment.Count), shipment.SecondsLeft))
        .ToList());

    /// <summary>Call once every town is back.</summary>
    public void Restore(ShipmentsState state)
    {
        DeliveredCount = state.DeliveredCount;
        foreach (ShipmentState saved in state.Shipments)
        {
            if (towns.All.ElementAtOrDefault(saved.ToTown) is Town to && items.Find(saved.Goods.ItemId) is ItemDefinition item)
            {
                _shipments.Add(new Shipment(to, item, saved.Goods.Count, saved.SecondsLeft));
            }
        }
    }

    private int IndexOf(Town town) => towns.All.Index().First(entry => entry.Item == town).Index;
}
