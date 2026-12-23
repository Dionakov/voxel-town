using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>The people and what they build and own: furniture, buildings, stock, trade. One object per town, so that there can be several.</summary>
public class Town
{
    public Villagers Villagers { get; }
    public Fixtures Fixtures { get; }
    public BuildingInspector Buildings { get; }
    public Machines Machines { get; }
    public ConstructionSites Sites { get; }
    public Chests Chests { get; }
    public StockGoals Goals { get; }
    public ProductionLog Production { get; } = new(TimeOfDay.DefaultDayLengthSeconds);
    public Workshops Workshops { get; }
    public Crews Crews { get; }
    public Trade Trade { get; }
    public Recruiter Recruiter { get; }
    public Arrivals Arrivals { get; }
    public Rails Rails { get; }
    public Minecarts Minecarts { get; }

    /// <summary>The player is back after a while. With how the stock changed meanwhile.</summary>
    public event Action<IReadOnlyDictionary<ItemDefinition, int>>? PlayerCameBack;

    private readonly DistantWork _distantWork;
    private readonly ItemCatalog _items;

    /// <param name="edits">Holds what was built before.</param>
    /// <param name="isOccupied">Somebody is there, so no block can be.</param>
    public Town(WorldEdits edits, IBlockSpace blocks, WalkGrid grid, Func<Vector3I, bool> isOccupied, Villagers villagers, ItemCatalog items, Traits traits, PeopleMaker peopleMaker, Purse purse)
    {
        Villagers = villagers;
        _items = items;
        Fixtures = new Fixtures(edits, blocks.GetBlock);
        Buildings = new BuildingInspector(BuildingInspector.LoadTypes(), Fixtures, blocks);
        Machines = new Machines(Machines.LoadTypes(), Fixtures, blocks);
        Sites = new ConstructionSites(blocks, items);
        Chests = new Chests(Fixtures, items);
        Rails = new Rails(Fixtures, Chests);
        Minecarts = new Minecarts(Fixtures, Rails, Chests, items);
        Goals = new StockGoals(StockGoals.LoadTasks(), Chests, items);
        _distantWork = new DistantWork(Production, Chests, Goals, items);
        Workshops = new Workshops(Goals, villagers);
        BuildWork building = new(Sites, Chests, blocks, grid, isOccupied, villagers.Claims, items);
        Crews = new Crews(Crews.LoadTypes(), villagers, job => job == Jobs.Builder ? Sites.All.Count : Goals.MeasureNeed(job, building.CountMissing()), new SeededRandom(GD.Randi()));
        villagers.Work = new TownWork(blocks, grid, Fixtures, Buildings, Machines, Chests, Goals, villagers.Claims, building, Crews, Production, items, new SeededRandom(GD.Randi()));
        Trade = new Trade(new PriceBook(), peopleMaker, purse);
        Recruiter = new Recruiter(Trade, traits, Buildings, villagers, grid);
        Arrivals = new Arrivals(Recruiter, Buildings, Chests, villagers, peopleMaker);
    }

    public TownState GetState() => new(Trade.GetState(), Chests.GetState(), Goals.GetState(), Sites.GetState(), Production.GetState(), Arrivals.GetState(), Minecarts.GetState());

    /// <summary>Call once, after the villagers are back.</summary>
    /// <param name="state">Null for a new town.</param>
    public void Start(TownState? state)
    {
        if (state?.Trade != null)
        {
            Trade.Restore(state.Trade);
        }
        if (state?.Chests != null)
        {
            Chests.Restore(state.Chests);
        }
        if (state?.Goals != null)
        {
            Goals.Restore(state.Goals);
        }
        if (state?.Sites != null)
        {
            Sites.Restore(state.Sites);
        }
        if (state?.Production != null)
        {
            Production.Restore(state.Production);
        }
        if (state?.Arrivals != null)
        {
            Arrivals.Restore(state.Arrivals);
        }
        if (state?.Minecarts != null)
        {
            Minecarts.Restore(state.Minecarts);
        }
        Trade.FillForHire(Villagers.All.Select(villager => villager.Person.Name));
    }

    public void OnBlockChanged(Vector3I position)
    {
        Fixtures.OnBlockChanged(position);
        Buildings.OnBlockChanged(position);
        Sites.OnBlockChanged(position);
    }

    /// <summary>How many of what a goal wants there are.</summary>
    public int CountFor(Goal goal) => goal.Kind switch
    {
        GoalKind.Fixture => Fixtures.Find(goal.Target).Count,
        GoalKind.Building => Buildings.ListValid(goal.Target).Count(),
        GoalKind.ComfortableBuilding => Buildings.ListComfortable(goal.Target).Count(),
        GoalKind.Villagers => Villagers.Count,
        GoalKind.VillagersWithJob => Villagers.All.Count(villager => villager.Worker.Job != Jobs.None),
        GoalKind.VillagersWithTool => Villagers.All.Count(villager => villager.Worker.Tool != null),
        GoalKind.VillagersWithCart => Villagers.All.Count(villager => villager.Worker.Cart != null),
        GoalKind.Foremen => Crews.CountForemen(),
        GoalKind.GoodsByMinecart => Minecarts.CarriedCount,
        GoalKind.Stock => Chests.CountOf(_items.Get(goal.Target)),
        GoalKind.MadePerDay => Production.CountMade(goal.Target),
        _ => throw new ArgumentOutOfRangeException(nameof(goal), goal.Kind, "Not something a town has"),
    };

    /// <summary>Null if that block can be broken.</summary>
    public string? ExplainProtection(Vector3I position)
    {
        if (Chests.Find(position) is { IsEmpty: false })
            return "Empty the chest before you break it";
        return Minecarts.Find(position) is { Load.IsEmpty: false } ? "Wait until the minecart has unloaded" : null;
    }

    public void Tick(double delta)
    {
        Trade.Prices.Tick(delta);
        TickWork(delta);
        Arrivals.Tick(delta);
        Crews.Tick(delta);
        Minecarts.Tick(delta);
    }

    /// <summary>The last day of production is only forgotten while people work: far away, it is the rate to go on with.</summary>
    private void TickWork(double delta)
    {
        if (Villagers.Count > 0 && !Villagers.IsAnybodyThere)
        {
            _distantWork.Tick(delta);
            return;
        }
        Production.Tick(delta);
        if (_distantWork.TakeChanges() is { Count: > 0 } changes)
        {
            PlayerCameBack?.Invoke(changes);
        }
    }
}
