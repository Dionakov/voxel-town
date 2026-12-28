using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>One town: its villagers and everything they build and own. The game can have several towns.</summary>
public class Town
{
    /// <summary>How far the land of a town reaches around its flag, in blocks.</summary>
    public const int Radius = 128;
    public static readonly StringName FlagKey = "town_flag";
    /// <summary>
    /// The share of each stock goal that a town keeps for itself, instead of selling it or sending it to other towns.
    /// </summary>
    private const double KeptShare = 0.5;

    public string Name { get; }
    /// <summary>
    /// The position of the flag, at the middle of the town's land. Null for the first town: it has no flag, and owns
    /// all the land outside the other towns.
    /// </summary>
    public Vector3I? Flag { get; }
    public Villagers Villagers { get; }
    public Fixtures Fixtures { get; }
    public BuildingInspector Buildings { get; }
    public Machines Machines { get; }
    public ConstructionSites Sites { get; }
    /// <summary>Explains what the sites wait for.</summary>
    public SiteSupplies Supplies { get; }
    public SiteWatch SiteWatch { get; }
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
    /// <summary>How much of each item this town wants to have. The other towns send what is missing.</summary>
    public Orders Orders { get; }
    public Recruiter Recruiter { get; }
    public Arrivals Arrivals { get; }
    public Minecarts Minecarts { get; }

    /// <summary>
    /// Raised when the player returns after being far away. It gives how much the stock of
    /// each item changed in the meantime.
    /// </summary>
    public event Action<IReadOnlyDictionary<ItemDefinition, int>>? PlayerCameBack;

    private readonly DistantWork _distantWork;
    private readonly ItemCatalog _items;
    private readonly IBlockSpace _blocks;

    /// <param name="fixtures">The fixtures on the land of this town only.</param>
    public Town(Country country, Fixtures fixtures, Villagers villagers, string name, Vector3I? flag = null)
    {
        (IBlockSpace blocks, WalkGrid grid, Func<Vector3I, bool> isOccupied, Rails rails, Purse purse, ItemCatalog items, Traits traits, PeopleMaker peopleMaker) = country;
        Name = name;
        Flag = flag;
        Villagers = villagers;
        _items = items;
        _blocks = blocks;
        Fixtures = fixtures;
        Buildings = new BuildingInspector(BuildingInspector.LoadTypes(), Fixtures, blocks);
        Machines = new Machines(Machines.LoadTypes(), Fixtures, blocks);
        Sites = new ConstructionSites(blocks, items);
        Demolition = new Demolition(blocks, items);
        Chests = new Chests(Fixtures, items);
        Minecarts = new Minecarts(Fixtures, rails, items);
        History = new TownHistory(() => villagers.Count, Production, TimeOfDay.DefaultDayLengthSeconds);
        Goals = new StockGoals(StockGoals.LoadTasks(), Chests, items);
        Trade = new Trade(new PriceBook(), peopleMaker, purse);
        Sales = new Sales(Trade, Chests, CountSpare, Production, items);
        _distantWork = new DistantWork(Production, Chests, Goals, purse, items);
        Workshops = new Workshops(Goals, villagers);
        BuildWork building = new(Sites, Chests, blocks, grid, isOccupied, villagers, items);
        IReadOnlyList<CrewType> crews = Crews.LoadTypes();
        Priorities = new Priorities(Goals, Sites, building, crews, villagers);
        Crews = new Crews(crews, villagers, Priorities, job => job == Jobs.Builder ? Sites.All.Count : Goals.MeasureNeed(job, building.CountMissing()), new SeededRandom(GD.Randi()));
        TownWork work = new(blocks, grid, Fixtures, Buildings, Machines, Chests, Goals, Priorities, villagers.Claims, building, Production, items, new SeededRandom(GD.Randi()));
        Supplies = new SiteSupplies(Sites, Chests, Goals, Priorities, building, items, work.ExplainMissingStation);
        SiteWatch = new SiteWatch(Sites, Supplies);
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

    /// <summary>
    /// Whether the position is on the land around the town's flag. Always false for the
    /// first town, which has no flag.
    /// </summary>
    public bool IsAroundFlag(Vector3I position) => Flag is Vector3I flag && IsAround(position, flag);

    /// <summary>Whether the position is within Radius of the flag. Only the horizontal distance counts.</summary>
    public static bool IsAround(Vector3I position, Vector3I flag) => new Vector2I(position.X - flag.X, position.Z - flag.Z).Length() <= Radius;

    /// <summary>
    /// Adds a villager who moves here from another town. They keep their tool, their cart and their job, but leave
    /// their crew. A foreman has no job afterwards.
    /// </summary>
    /// <param name="bed">The bed they get here. Null if there is none for them yet.</param>
    public void TakeIn(VillagerState person, Vector3I cell, Vector3I? bed)
    {
        WorkerState worker = person.Worker!;
        string job = worker.Job == Jobs.Foreman ? Jobs.None : worker.Job;
        Villagers.Add(person with { Cell = cell, StrollCenter = cell, Destination = null, Bed = bed, Worker = worker with { Job = job, CrewId = null } });
    }

    public TownState GetState() => new(
        Trade.GetState(),
        Chests.GetState(),
        Goals.GetState(),
        Sites.GetState(),
        Production.GetState(),
        Arrivals.GetState(),
        Minecarts.GetState(),
        Orders.GetState(),
        Sales.GetState(),
        History.GetState(),
        Priorities.GetState());

    /// <summary>
    /// Loads the saved state of the town and fills the list of people for hire. Call it once, after
    /// the villagers have been restored.
    /// </summary>
    /// <param name="state">Null for a new town.</param>
    public void Start(TownState? state)
    {
        if (state != null)
        {
            Trade.Restore(state.Trade);
            Chests.Restore(state.Chests);
            Goals.Restore(state.Goals);
            Sites.Restore(state.Sites);
            Production.Restore(state.Production);
            Arrivals.Restore(state.Arrivals);
            Minecarts.Restore(state.Minecarts);
            Orders.Restore(state.Orders);
            Sales.Restore(state.Sales);
            History.Restore(state.History);
            Priorities.Restore(state.Priorities);
        }
        Trade.FillForHire(Villagers.All.Select(villager => villager.Person.Name));
    }

    /// <summary>
    /// Call it after Fixtures has been told about the change, because the buildings are checked against the fixtures.
    /// </summary>
    public void OnBlockChanged(Vector3I position)
    {
        Buildings.OnBlockChanged(position);
        Sites.OnBlockChanged(position);
    }

    /// <summary>
    /// How many of an item the town can sell or send away, without going below what it keeps
    /// for its goals and its own orders.
    /// </summary>
    public int CountSpare(ItemDefinition item)
    {
        int kept = Math.Max((int)(Goals.GetGoal(item) * KeptShare), Orders.Get(item));
        return Math.Max(Chests.CountOf(item) - kept, 0);
    }

    /// <summary>How much of the goal's target this town has now, to compare with what the goal asks for.</summary>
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
        GoalKind.Outposts => MiningReach.CountOutposts(_blocks, Chests.All.Keys, goal.Target),
        GoalKind.Towns => 1,
        GoalKind.VillagersInNewTowns => Flag == null ? 0 : Villagers.Count,
        GoalKind.StockGoals => Goals.Tasks.Count(task => Goals.GetGoal(task) > 0),
        GoalKind.Stock => Chests.CountOf(_items.Get(goal.Target)),
        GoalKind.MadePerDay => Production.CountMade(goal.Target),
        _ => throw new ArgumentOutOfRangeException(nameof(goal), goal.Kind, "Not something a town has"),
    };

    /// <summary>Why the player can't break the block at that position. Null if they can.</summary>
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

    /// <summary>
    /// Advances either the real work or the estimate for a town that is far from the player. The production log must
    /// not advance while the player is away: DistantWork uses the last real day as the rate to continue with.
    /// </summary>
    private void TickWork(double delta)
    {
        if (Villagers.Count > 0 && !Villagers.IsAnybodyThere)
        {
            _distantWork.Tick(delta);
            return;
        }
        Production.Tick(delta);
        SiteWatch.Tick(delta);
        if (_distantWork.TakeChanges() is { Count: > 0 } changes)
        {
            PlayerCameBack?.Invoke(changes);
        }
    }
}
