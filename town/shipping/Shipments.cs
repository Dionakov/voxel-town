using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Carriers bring the goods that a town ordered from another town that can spare them. Both towns need a Trade
/// Spot. Carriers don't really walk between towns: each trip is a timer, and carriers are only shown on the parts
/// of the route that follow a road.
/// </summary>
public class Shipments(Towns towns, TradeRoutes routes)
{
    private const double SecondsBetweenChecks = 5.0;
    private const double SecondsToLoad = 2.0;
    private const string TradeCounterKey = "trade_counter";

    private readonly List<Trip> _trips = [];
    private double _secondsToCheck;

    public IReadOnlyList<Trip> All => _trips;
    /// <summary>How many items have been delivered since the start of the game.</summary>
    public int DeliveredCount { get; private set; }

    public static Vector3I? FindTradeSpot(Town town) => town.Buildings.ListValid(TradeCounterKey).Cast<Vector3I?>().FirstOrDefault();

    public int CountUnderway(Town to, ItemDefinition item) =>
        _trips.Where(trip => trip.End == to).Sum(trip => trip.Carrier.Load.CountOf(item));

    /// <summary>The errand of a carrier: load the goods at the Trade Spot, then leave for the other town.</summary>
    public ErrandChoice FindErrand(Town home, Worker carrier, TownWork work)
    {
        if (FindTradeSpot(home) is not Vector3I counter)
            return ErrandChoice.None("Needs a Trade Spot to leave from");
        return FindDestination(home) is Town destination
            ? new Errand($"Loading goods for the {destination.Name.ToLower()}", counter, LoadAndLeave(home, carrier, counter, work), IsShared: true)
            : ErrandChoice.None("No other town has ordered what this one can spare");
    }

    private IEnumerable<Step> LoadAndLeave(Town home, Worker carrier, Vector3I counter, TownWork work)
    {
        yield return new GoStep(counter, work.ListCellsAround(counter, carrier.Walker.Cell));
        yield return new WorkStep(counter, SecondsToLoad);
        Leave(home, carrier);
    }

    private void Leave(Town home, Worker carrier)
    {
        if (FindDestination(home) is not Town destination || FindRoute(home, destination) is not TradeRoute route)
            return;
        LoadOrders(home, destination, carrier.Load);
        carrier.Leave();
        _trips.Add(new Trip(carrier, home, destination, route));
    }

    /// <summary>The route between the Trade Spots of two towns. Null if one of the towns has no Trade Spot.</summary>
    private TradeRoute? FindRoute(Town home, Town destination) =>
        FindTradeSpot(home) is Vector3I start && FindTradeSpot(destination) is Vector3I end ? routes.Find(start, end) : null;

    /// <summary>The town that ordered the most items that this one can spare. Null if there is none.</summary>
    private Town? FindDestination(Town home) => towns.All
        .Where(town => town != home && FindTradeSpot(town) != null)
        .Select(town => (Town: town, Count: town.Orders.All.Keys.Sum(item => CountToSend(home, town, item))))
        .Where(candidate => candidate.Count > 0)
        .OrderByDescending(candidate => candidate.Count)
        .FirstOrDefault().Town;

    private int CountToSend(Town from, Town to, ItemDefinition item) =>
        Math.Clamp(to.Orders.Get(item) - to.Chests.CountOf(item) - CountUnderway(to, item), 0, from.CountSpare(item));

    private void LoadOrders(Town from, Town to, Load load)
    {
        foreach (ItemDefinition item in to.Orders.All.Keys)
        {
            load.Add(item, from.Chests.Take(item, Math.Min(CountToSend(from, to, item), load.FreeSpace)));
        }
    }

    public void Tick(double delta)
    {
        foreach (Trip trip in _trips)
        {
            trip.Tick(delta);
        }
        foreach (Trip trip in _trips.Where(trip => trip.HasArrived).ToList())
        {
            Arrive(trip);
        }
        _secondsToCheck -= delta;
        if (_secondsToCheck <= 0.0)
        {
            _secondsToCheck = SecondsBetweenChecks;
            LeaveUnseen();
        }
    }

    private void Arrive(Trip trip)
    {
        Load load = trip.Carrier.Load;
        DeliveredCount += trip.End.Chests.Unload(load);
        if (trip.IsReturning)
        {
            // The carrier keeps the goods that don't fit, and puts them in a chest later like after any other work.
            _trips.Remove(trip);
            trip.Carrier.ComeBack();
        }
        else if (load.IsEmpty)
        {
            LoadOrders(trip.Destination, trip.Home, load);
            trip.TurnBack();
        }
    }

    /// <summary>
    /// Sends off the carriers of towns that are far from the player. Their villagers aren't simulated, so they
    /// can't walk to the Trade Spot first.
    /// </summary>
    private void LeaveUnseen()
    {
        foreach (Town town in towns.All.Where(town => !town.Villagers.IsAnybodyThere))
        {
            foreach (Worker carrier in ListCarriers(town).Where(carrier => !carrier.IsAway && carrier.Load.IsEmpty))
            {
                carrier.Stop();
                Leave(town, carrier);
            }
        }
    }

    public static IEnumerable<Worker> ListCarriers(Town town) =>
        town.Villagers.All.Select(villager => villager.Worker).Where(worker => worker.Job == Jobs.Carrier);

    public ShipmentsState GetState() => new(DeliveredCount, _trips.Select(GetState).ToList());

    private TripState GetState(Trip trip) => new(
        IndexOf(trip.Home),
        IndexOf(trip.Destination),
        trip.Home.Villagers.All.Index().First(entry => entry.Item.Worker == trip.Carrier).Index,
        trip.SecondsLeft,
        trip.IsReturning);

    /// <summary>Restores the trips. Call it once every town and its villagers have been restored.</summary>
    public void Restore(ShipmentsState state)
    {
        DeliveredCount = state.DeliveredCount;
        foreach (TripState saved in state.Trips)
        {
            if (towns.All.ElementAtOrDefault(saved.HomeIndex) is Town home
                && towns.All.ElementAtOrDefault(saved.DestinationIndex) is Town destination
                && home.Villagers.All.ElementAtOrDefault(saved.CarrierIndex) is Villager villager
                && FindRoute(home, destination) is TradeRoute route)
            {
                Trip trip = new(villager.Worker, home, destination, route);
                trip.Continue(saved.SecondsLeft, saved.IsReturning);
                villager.Worker.Leave();
                _trips.Add(trip);
            }
        }
    }

    private int IndexOf(Town town) => towns.All.Index().First(entry => entry.Item == town).Index;
}
