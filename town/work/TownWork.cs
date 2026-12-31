using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Finds the next errand of each villager. After a fight, they rest or help others. If not, they first put down what they carry, then eat or sleep, then fetch a
/// tool or a cart, and then do their job. If no chest has room for what they carry, they still eat and sleep.
/// </summary>
public class TownWork(
    IBlockSpace blocks,
    WalkGrid grid,
    Fixtures fixtures,
    BuildingInspector buildings,
    Machines machines,
    Chests chests,
    StockGoals goals,
    Priorities priorities,
    Claims claims,
    BuildWork building,
    ProductionLog production,
    ItemCatalog items,
    SeededRandom random)
{
    /// <summary>How far from a chest villagers work, in blocks.</summary>
    public const int WorkDistance = 48;
    /// <summary>How far from a block villagers stand to use it, at most, in blocks.</summary>
    private const int MaxReach = 2;
    /// <summary>The status of a villager who has nothing to do because no goal is missing anything.</summary>
    public const string GoalsReached = "Every stock goal is reached";

    /// <summary>Raised when a villager makes, gathers or earns something: the villager, the item id and the count.</summary>
    public event Action<Worker, StringName, int>? Made;

    private readonly DailyLife _dailyLife = new();
    private readonly Equipment _equipment = new(goals);
    private readonly Dictionary<string, Func<Worker, TownWork, ErrandChoice>> _specialJobs = [];

    /// <summary>Finds what somebody must do before anything else, after a fight. Null for nothing.</summary>
    public Func<Worker, TownWork, Errand?> FindUrgentErrand { get; set; } = (_, _) => null;

    public IBlockSpace Blocks => blocks;
    public Chests Chests => chests;
    public Machines Machines => machines;
    public BuildWork Building => building;
    public ProductionLog Production => production;
    public ItemCatalog Items => items;
    public SeededRandom Random => random;

    /// <summary>Adds a job that has no stock goal, such as foreman. The name comes from Jobs.</summary>
    public void AddSpecialJob(string job, Func<Worker, TownWork, ErrandChoice> findErrand) => _specialJobs[job] = findErrand;

    /// <summary>Adds to the production of the town and to the villager's own total.</summary>
    public void AddMade(Worker worker, StringName itemId, int count)
    {
        production.AddMade(itemId, count);
        worker.AddMade(itemId, count);
        Made?.Invoke(worker, itemId, count);
    }

    public bool IsUnlocked(Recipe recipe) => goals.IsRecipeUnlocked(recipe);

    /// <inheritdoc cref="StockGoals.HasEmptyGoal"/>
    public bool HasEmptyGoal(ItemDefinition item) => goals.HasEmptyGoal(item);

    /// <summary>How many goods of this task the chests lack for its stock goal and for the construction sites.</summary>
    public int CountMissing(WorkTask task)
    {
        IReadOnlyDictionary<ItemDefinition, int> missing = building.CountMissing();
        return goals.GetGoal(task) + task.OutputItemIds.Sum(itemId => missing.GetValueOrDefault(items.Get(itemId))) - goals.CountStock(task);
    }

    /// <inheritdoc cref="StockGoals.FindCraftTask"/>
    public CraftTask? FindCraftTask(ItemDefinition item) => goals.FindCraftTask(item);

    public ErrandChoice FindErrand(Worker worker)
    {
        if (FindUrgentErrand(worker, this) is Errand urgent)
            return urgent;
        _equipment.GiveUpUseless(worker);
        if (!worker.Load.IsEmpty)
        {
            return FindChest(worker, chest => HasRoomFor(chest, worker.Load)) is Vector3I store
                ? new Errand("Carrying things to a chest", store, PutDown(worker, store), IsShared: true)
                : _dailyLife.FindErrand(worker, this) ?? ErrandChoice.None(ExplainNoRoom(worker.Load));
        }
        return _dailyLife.FindErrand(worker, this) ?? _equipment.FindErrand(worker, this) ?? FindWork(worker);
    }

    private ErrandChoice FindWork(Worker worker)
    {
        if (worker.Job == Jobs.None)
            return ErrandChoice.None("Waiting for a job");
        // Nobody has another job next to a special one.
        return _specialJobs.TryGetValue(worker.Job, out Func<Worker, TownWork, ErrandChoice>? findErrand) ? findErrand(worker, this) : FindDuty(worker);
    }

    private ErrandChoice FindDuty(Worker worker)
    {
        List<Vector3I> workplaces = ListWorkplaces(worker);
        if (workplaces.Count == 0)
            return ErrandChoice.None("Needs a chest to work");
        Dictionary<string, string> obstacles = [];
        worker.Obstacles = obstacles;
        List<(Duty Duty, Errand Errand)> farAway = [];
        foreach (Duty duty in priorities.ListToDo(worker))
        {
            ErrandChoice choice = FindErrand(worker, duty, workplaces);
            if (choice.Errand is Errand errand && priorities.IsLeftToNeighbors(worker, duty, errand.Target))
            {
                farAway.Add((duty, errand));
                obstacles[duty.Id] = "Left to the people who live there";
                continue;
            }
            ErrandChoice ready = Prepare(worker, duty, choice);
            if (ready.Errand != null)
                return ready;
            obstacles[duty.Id] = ready.Reason;
        }
        // There is nothing else to do, so help the people who live far away.
        foreach ((Duty duty, Errand errand) in farAway)
        {
            ErrandChoice ready = Prepare(worker, duty, errand);
            if (ready.Errand == null)
                continue;
            obstacles.Remove(duty.Id);
            return ready;
        }
        if (obstacles.Count > 0)
            return ErrandChoice.None(obstacles.Values.First());
        if (worker.Jobs.Any(goals.HasGoalFor))
            return ErrandChoice.None(GoalsReached);
        return ErrandChoice.None(worker.Jobs.Contains(Jobs.Builder) ? BuildWork.NothingToBuild : "No stock goal for this job");
    }

    /// <summary>Makes the errand part of a duty. If a tool is missing, the villager gets it first.</summary>
    private ErrandChoice Prepare(Worker worker, Duty duty, ErrandChoice choice)
    {
        ErrandChoice ready = choice.Errand != null && duty.Task is { NeedsTool: true } task && !worker.HasTool(task.ToolKind)
            ? _equipment.FindNeededTool(worker, this, task.ToolKind)
            : choice;
        if (ready.Errand is not Errand errand)
            return ready;
        if (worker.Jobs.Count > 1 || priorities.ChoosesJob(worker))
        {
            worker.TakeJob(duty.Job);
        }
        return errand with { DutyId = duty.Id, Job = duty.Job };
    }

    private ErrandChoice FindErrand(Worker worker, Duty duty, IReadOnlyList<Vector3I> workplaces)
    {
        if (duty.Task is not WorkTask task)
            return building.FindErrand(worker, this);
        string reason = "";
        foreach (Vector3I chest in workplaces)
        {
            ErrandChoice choice = task.FindErrand(worker, this, chest);
            if (choice.Errand != null)
                return choice;
            // Keep the reason found at the first chest, which is the most useful one to the player.
            reason = reason == "" ? choice.Reason : reason;
        }
        return ErrandChoice.None(reason);
    }

    /// <summary>
    /// The chests to search work around: first those near the villager's bed, then the others, nearest first. A chest
    /// close to another one is left out, because the search would find the same things.
    /// </summary>
    private List<Vector3I> ListWorkplaces(Worker worker)
    {
        List<Vector3I> workplaces = [];
        foreach (Vector3I chest in SortByDistance(chests.All.Keys, worker))
        {
            if (workplaces.All(other => other.DistanceTo(chest) > WorkDistance / 2.0f))
            {
                workplaces.Add(chest);
            }
        }
        return workplaces;
    }

    /// <summary>
    /// The nearest block of the wanted types that nobody else is working on. Null if
    /// there is none within maxDistance.
    /// </summary>
    public Vector3I? FindNearest(Worker worker, Vector3I center, Func<BlockType, bool> isWanted, Func<Vector3I, bool>? isGood = null, int maxDistance = WorkDistance)
    {
        HashSet<BlockId> wanted = BlockRegistry.BlockTypes.Where(isWanted).Select(type => type.Id).ToHashSet();
        return BlockSearch.FindNearest(blocks, center, maxDistance, wanted, position => IsFree(worker, position) && (isGood?.Invoke(position) ?? true));
    }

    /// <summary>The nearest chest that meets the condition and that this villager can reach. Null if there is none.</summary>
    public Vector3I? FindChest(Worker worker, Func<Chest, bool> willDo) =>
        chests.FindNearest(worker.Walker.Cell, (position, chest) => willDo(chest) && IsFree(worker, position));

    /// <summary>Whether the chest can take at least a part of the load.</summary>
    private static bool HasRoomFor(Chest chest, Load load) => chest.FreeSpace > 0 && load.Counts.Keys.Any(chest.Accepts);

    private string ExplainNoRoom(Load load)
    {
        if (chests.All.Count == 0)
            return "Needs a chest to put things in";
        ItemDefinition item = load.Counts.Keys.First();
        if (!chests.All.Values.Any(chest => load.Counts.Keys.Any(chest.Accepts)))
            return $"No chest accepts {item.DisplayName.ToLower()}";
        List<Vector3I> withRoom = chests.All.Where(entry => HasRoomFor(entry.Value, load)).Select(entry => entry.Key).ToList();
        if (withRoom.Count == 0)
            return chests.All.Values.Any(chest => chest.FreeSpace > 0) ? $"Every chest for {item.DisplayName.ToLower()} is full" : "Every chest is full";
        return withRoom.Any(IsLandLoaded) ? "Can't get to a chest with room" : "Waiting for the land around the chest";
    }

    /// <summary>How many of an item there are in all the chests that this villager can reach.</summary>
    public int CountInReach(Worker worker, ItemDefinition item) =>
        chests.All.Where(entry => IsFree(worker, entry.Key)).Sum(entry => entry.Value.CountOf(item));

    /// <summary>The station that the villager prefers: near their bed if there is one, or else near them. Null if none is free.</summary>
    public Vector3I? FindStation(Worker worker, StringName blockKey) => SortByDistance(ListStations(blockKey), worker)
        .Where(position => IsFree(worker, position))
        .Cast<Vector3I?>()
        .FirstOrDefault();

    /// <summary>First the places near the villager's bed, then the others, nearest first.</summary>
    private static IEnumerable<Vector3I> SortByDistance(IEnumerable<Vector3I> places, Worker worker) => places
        .OrderByDescending(worker.LivesNear)
        .ThenBy(place => (place - worker.Walker.Cell).LengthSquared());

    /// <summary>Why nobody can work at this kind of station. Null if there is one, even if somebody is using it now.</summary>
    public string? ExplainMissingStation(StringName blockKey) => ListStations(blockKey).Any() ? null : ExplainNothingBuilt(blockKey);

    /// <summary>Why FindStation() found nothing, to show the player.</summary>
    public string ExplainNoStation(Worker worker, StringName blockKey)
    {
        string station = BlockRegistry.GetByKey(blockKey).Name.ToLower();
        if (ListStations(blockKey).Any() && !ListStations(blockKey).Any(IsLandLoaded))
            return $"Waiting for the land around the {station}";
        if (ListStations(blockKey).Any(worker.OutOfReach.Contains))
            return $"Can't get to the {station}";
        if (ListStations(blockKey).Any())
            return $"Somebody else is at the {station}";
        return ExplainNothingBuilt(blockKey);
    }

    private string ExplainNothingBuilt(StringName blockKey)
    {
        string station = BlockRegistry.GetByKey(blockKey).Name.ToLower();
        return fixtures.Find(blockKey).Count > 0 ? $"The {station} isn't ready: use it to see what is missing" : $"No {station}";
    }

    private IEnumerable<Vector3I> ListStations(StringName blockKey) =>
        buildings.FindType(blockKey) != null ? buildings.ListValid(blockKey) : fixtures.Find(blockKey);

    /// <summary>
    /// Whether this villager can go to a block now: nobody else is working on it, they haven't recently failed to
    /// reach it, and the land around it is loaded.
    /// </summary>
    public bool IsFree(Worker worker, Vector3I target) => !claims.IsTaken(target) && !worker.OutOfReach.Contains(target) && IsLandLoaded(target);

    /// <summary>
    /// Whether everything around a block is loaded. Just after a world is loaded, or when the player comes back
    /// from far away, a villager would find no place to stand there and give up.
    /// </summary>
    private bool IsLandLoaded(Vector3I target)
    {
        BlockBox chunks = new(WorldCoords.BlockToChunk(target - MaxReach * Vector3I.One), WorldCoords.BlockToChunk(target + MaxReach * Vector3I.One));
        return chunks.Cells.All(chunk => blocks.IsLoaded(WorldCoords.ChunkToBlock(chunk)));
    }

    /// <summary>The cells where one can stand to reach a block or its other half.</summary>
    /// <inheritdoc cref="WalkGrid.ListCellsAround"/>
    public IEnumerable<Vector3I> ListCellsAround(Vector3I target, Vector3I origin, int reachSideways = 1, int reachUp = 1) =>
        grid.ListCellsAround(PairedBlocks.ListHalves(target, BlockRegistry.GetType(blocks.GetBlock(target))), origin, reachSideways, reachUp);

    public DigStep Dig(Vector3I target, ToolStats tool, bool keepsDrops = true) =>
        new(target, tool, new BlockDigger(new BlockBreaker(), items, random, blocks.GetBlock), blocks, keepsDrops ? Collect : null);

    /// <summary>
    /// Puts the items in the villager's load and counts them as made. Byproducts that the town
    /// has enough of are thrown away.
    /// </summary>
    public void Collect(Worker worker, IReadOnlyList<ItemStack> stacks)
    {
        foreach (ItemStack stack in stacks.Where(stack => goals.IsWorthKeeping(stack.Item)))
        {
            worker.Load.Add(stack.Item, stack.Count);
            AddMade(worker, stack.Item.Id, stack.Count);
        }
    }

    private IEnumerable<Step> PutDown(Worker worker, Vector3I position)
    {
        yield return new GoStep(position, ListCellsAround(position, worker.Walker.Cell));
        yield return new WorkStep(position, seconds: 0.5);
        if (chests.Find(position) is Chest chest)
        {
            worker.Load.MoveTo(chest);
        }
    }
}
