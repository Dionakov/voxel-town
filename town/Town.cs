using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>The people and what they build and own: furniture, buildings, stock, trade. One object per town, so that there can be several.</summary>
public class Town
{
    /// <summary>How far a town with a flag goes around it, in blocks.</summary>
    public const int Radius = 128;
    public static readonly StringName FlagKey = "town_flag";
    /// <summary>Of each stock goal: a town never gives away the rest.</summary>
    private const double KeptShare = 0.5;

    public string Name { get; }
    /// <summary>The middle of its land. Null for the first town, which has all the land that no other town has.</summary>
    public Vector3I? Flag { get; }
    public Villagers Villagers { get; }
    public Fixtures Fixtures { get; }
    public BuildingInspector Buildings { get; }
    public Machines Machines { get; }
    public ConstructionSites Sites { get; }
    public Demolition Demolition { get; }
    public Chests Chests { get; }
    public StockGoals Goals { get; }
    public Priorities Priorities { get; }
    public ProductionLog Production { get; } = new(TimeOfDay.DefaultDayLengthSeconds);
    public TownHistory History { get; }
    public Records Records { get; }
    public Workshops Workshops { get; }
    public Crews Crews { get; }
    public Trade Trade { get; }
    public Sales Sales { get; }
    /// <summary>From other towns.</summary>
    public Orders Orders { get; }
    public Recruiter Recruiter { get; }
    public Arrivals Arrivals { get; }
    public Minecarts Minecarts { get; }

    /// <summary>The player is back after a while. With how the stock changed meanwhile.</summary>
    public event Action<IReadOnlyDictionary<ItemDefinition, int>>? PlayerCameBack;

    private readonly DistantWork _distantWork;
    private readonly ItemCatalog _items;

    /// <param name="fixtures">The ones of this town.</param>
    public Town(Country country, Fixtures fixtures, Villagers villagers, string name, Vector3I? flag = null)
    {
        (IBlockSpace blocks, WalkGrid grid, Func<Vector3I, bool> isOccupied, Rails rails, Purse purse, ItemCatalog items, Traits traits, PeopleMaker peopleMaker) = country;
        Name = name;
        Flag = flag;
        Villagers = villagers;
        _items = items;
        Fixtures = fixtures;
        Buildings = new BuildingInspector(BuildingInspector.LoadTypes(), Fixtures, blocks);
        Machines = new Machines(Machines.LoadTypes(), Fixtures, blocks);
        Sites = new ConstructionSites(blocks, items);
        Demolition = new Demolition(blocks, items);
        Chests = new Chests(Fixtures, items);
        Minecarts = new Minecarts(Fixtures, rails, items);
        History = new TownHistory(() => villagers.Count, Production, TimeOfDay.DefaultDayLengthSeconds);
        Goals = new StockGoals(StockGoals.LoadTasks(), Chests, items, () => villagers.Count);
        Trade = new Trade(new PriceBook(), peopleMaker, purse);
        Sales = new Sales(Trade, Chests, CountSpare, Production, items);
        _distantWork = new DistantWork(Production, Chests, Goals, purse, items);
        Workshops = new Workshops(Goals, villagers);
        BuildWork building = new(Sites, Chests, blocks, grid, isOccupied, villagers.Claims, items);
        IReadOnlyList<CrewType> crews = Crews.LoadTypes();
        Priorities = new Priorities(Goals, Sites, building, crews, villagers);
        Crews = new Crews(crews, villagers, Priorities, job => job == Jobs.Builder ? Sites.All.Count : Goals.MeasureNeed(job, building.CountMissing()), new SeededRandom(GD.Randi()));
        TownWork work = new TownWork(blocks, grid, Fixtures, Buildings, Machines, Chests, Goals, Priorities, villagers.Claims, building, Production, items, new SeededRandom(GD.Randi()));
        work.AddSpecialJob(Jobs.Foreman, Crews.FindRound);
        work.AddSpecialJob(Jobs.Merchant, Sales.FindErrand);
        villagers.Work = work;
        Records = new Records(villagers);
        work.Made += (worker, itemId, count) =>
        {
            if (items.Find(itemId) is ItemDefinition item && Goals.GetGoal(item) > 0)
            {
                Records.OnMade(worker, item, count);
            }
        };
        Orders = new Orders(items);
        Recruiter = new Recruiter(Trade, traits, Buildings, villagers, grid);
        Sites.Finished += site =>
        {
            if (site.TakesDown != null)
            {
                Recruiter.Rehouse(site.TakesDown);
            }
        };
        Arrivals = new Arrivals(Recruiter, Buildings, Chests, villagers, peopleMaker);
    }

    /// <summary>Never true for the first town.</summary>
    public bool IsAroundFlag(Vector3I position) => Flag is Vector3I flag && IsAround(position, flag);

    /// <summary>However high or deep.</summary>
    public static bool IsAround(Vector3I position, Vector3I flag) => new Vector2I(position.X - flag.X, position.Z - flag.Z).Length() <= Radius;

    /// <summary>Somebody comes from another town, with their tool, their cart and their job. They leave their crew.</summary>
    /// <param name="bed">Null for no home yet.</param>
    public void TakeIn(VillagerState person, Vector3I cell, Vector3I? bed)
    {
        WorkerState worker = person.Worker!;
        string job = worker.Job == Jobs.Foreman ? Jobs.None : worker.Job;
        Villagers.Add(person with { Cell = cell, StrollCenter = cell, Destination = null, Bed = bed, Worker = worker with { Job = job, CrewId = null } });
    }

    public TownState GetState() => new(Trade.GetState(), Chests.GetState(), Goals.GetState(), Sites.GetState(), Production.GetState(), Arrivals.GetState(), Minecarts.GetState(), Orders.GetState(), Sales.GetState(), History.GetState(), Priorities.GetState());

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
        if (state?.Orders != null)
        {
            Orders.Restore(state.Orders);
        }
        if (state?.Sales != null)
        {
            Sales.Restore(state.Sales);
        }
        if (state?.History != null)
        {
            History.Restore(state.History);
        }
        if (state?.Priorities != null)
        {
            Priorities.Restore(state.Priorities);
        }
        Trade.FillForHire(Villagers.All.Select(villager => villager.Person.Name));
    }

    /// <summary>Call after its fixtures know it.</summary>
    public void OnBlockChanged(Vector3I position)
    {
        Buildings.OnBlockChanged(position);
        Sites.OnBlockChanged(position);
    }

    /// <summary>What the town can do without.</summary>
    public int CountSpare(ItemDefinition item)
    {
        int kept = Math.Max((int)(Goals.GetGoal(item) * KeptShare), Orders.Get(item));
        return Math.Max(Chests.CountOf(item) - kept, 0);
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
        GoalKind.Towns => 1,
        GoalKind.VillagersInNewTowns => Flag == null ? 0 : Villagers.Count,
        GoalKind.Stock => Chests.CountOf(_items.Get(goal.Target)),
        GoalKind.MadePerDay => Production.CountMade(goal.Target),
        _ => throw new ArgumentOutOfRangeException(nameof(goal), goal.Kind, "Not something a town has"),
    };

    /// <summary>Null if that block can be broken.</summary>
    public string? ExplainProtection(Vector3I position)
    {
        if (Chests.Find(position) is { IsEmpty: false })
            return "Empty the chest before you break it";
        if (Minecarts.Find(position) is { Load.IsEmpty: false })
            return "Wait until the minecart has unloaded";
        return position == Flag ? "The town needs its flag" : null;
    }

    public void Tick(double delta)
    {
        Trade.Prices.Tick(delta);
        Recruiter.Tick(delta);
        History.Tick(delta);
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
