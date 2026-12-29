using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>The town of the player: its villagers and everything they build and own.</summary>
public class Town
{
    /// <summary>The share of each stock goal that the town keeps for itself instead of selling it.</summary>
    private const double KeptShare = 0.5;

    public Villagers Villagers { get; }
    public Fixtures Fixtures { get; }
    public Rails Rails { get; }
    public Purse Purse { get; } = new();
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

    /// <param name="edits">The player's changes to the world, which contain every fixture already built.</param>
    /// <param name="isPlayerAt">Whether the player's body is in that cell.</param>
    public Town(
        WorldEdits edits,
        IBlockSpace blocks,
        WalkGrid grid,
        Villagers villagers,
        Func<Vector3I, bool> isPlayerAt,
        ItemCatalog items,
        Traits traits,
        PeopleMaker peopleMaker)
    {
        Villagers = villagers;
        _items = items;
        _blocks = blocks;
        Fixtures = new Fixtures(edits, blocks.GetBlock);
        Rails = new Rails(Fixtures, position => Chests!.Find(position));
        Buildings = new BuildingInspector(BuildingInspector.LoadTypes(), Fixtures, blocks);
        Machines = new Machines(Machines.LoadTypes(), Fixtures, blocks);
        Sites = new ConstructionSites(blocks, items);
        Demolition = new Demolition(blocks, items);
        Chests = new Chests(Fixtures, items);
        Minecarts = new Minecarts(Fixtures, Rails, items);
        History = new TownHistory(() => villagers.Count, Production, TimeOfDay.DefaultDayLengthSeconds);
        Goals = new StockGoals(StockGoals.LoadTasks(), Chests, items);
        Trade = new Trade(new PriceBook(), peopleMaker, Purse);
        Sales = new Sales(Trade, Chests, CountSpare, Production, items);
        _distantWork = new DistantWork(Production, Chests, Goals, Purse, items);
        Workshops = new Workshops(Goals, villagers);
        BuildWork building = new(Sites, Chests, blocks, grid, cell => isPlayerAt(cell) || villagers.OverlapsBlock(cell), villagers, items);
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
        Recruiter = new Recruiter(Trade, traits, Buildings, villagers, grid);
        Sites.Finished += site =>
        {
            if (site.TakesDown != null)
            {
                Recruiter.Rehouse(site.TakesDown);
            }
        };
        Arrivals = new Arrivals(Recruiter, Buildings, Chests, villagers, peopleMaker, new SeededRandom(GD.Randi()));
    }

    public TownState GetState() => new(
        Trade.GetState(),
        Chests.GetState(),
        Goals.GetState(),
        Sites.GetState(),
        Production.GetState(),
        Arrivals.GetState(),
        Minecarts.GetState(),
        Sales.GetState(),
        History.GetState(),
        Priorities.GetState(),
        Recruiter.PlayerBed);

    /// <summary>
    /// Loads the saved state of the town, or offers the first people for hire in a new one. Call it once, after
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
            Sales.Restore(state.Sales);
            History.Restore(state.History);
            Priorities.Restore(state.Priorities);
            Recruiter.PlayerBed = state.PlayerBed;
        }
        else
        {
            Trade.OfferFirstPeople();
        }
    }

    public void OnBlockChanged(Vector3I position)
    {
        // The buildings are checked against the fixtures, so the fixtures come first.
        Fixtures.OnBlockChanged(position);
        Buildings.OnBlockChanged(position);
        Sites.OnBlockChanged(position);
    }

    /// <summary>How many of an item the town can sell without going below what it keeps for its goals.</summary>
    private int CountSpare(ItemDefinition item) => Math.Max(Chests.CountOf(item) - (int)(Goals.GetGoal(item) * KeptShare), 0);

    /// <summary>How much of the goal's target the town has now, to compare with what the goal asks for.</summary>
    public int CountFor(Goal goal) => goal.Kind switch
    {
        GoalKind.Fixture => Fixtures.Find(goal.Target).Count,
        GoalKind.Building => Buildings.ListValid(goal.Target).Count(),
        GoalKind.ComfortableBuilding => Buildings.ListComfortable(goal.Target).Count(),
        GoalKind.Villagers => Villagers.Count,
        GoalKind.VillagersWithJob => Villagers.All.Count(villager => villager.Worker.Job != Jobs.None),
        GoalKind.VillagersWithTool => Villagers.All.Count(villager => villager.Worker.Tool?.Tool is { IsBasic: false }),
        GoalKind.VillagersWithCart => Villagers.All.Count(villager => villager.Worker.Cart != null),
        GoalKind.Foremen => Crews.CountForemen(),
        GoalKind.GoodsByMinecart => Minecarts.CarriedCount,
        GoalKind.Outposts => MiningReach.CountOutposts(_blocks, Chests.All.Keys, goal.Target),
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
        return _blocks.GetBlock(position) == BlockRegistry.GetByKey(OldChests.BlockKey).Id ? "Open it instead: breaking it would ruin what's inside" : null;
    }

    public void Tick(double delta)
    {
        Trade.Tick(delta, Villagers.All.Select(villager => villager.Person.Name));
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
