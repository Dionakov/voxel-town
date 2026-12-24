using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Finds what each villager does next: put down what they carry, then their needs, then a tool and a cart, then their job.</summary>
public class TownWork(IBlockSpace blocks, WalkGrid grid, Fixtures fixtures, BuildingInspector buildings, Machines machines, Chests chests, StockGoals goals, Priorities priorities, Claims claims, BuildWork building, ProductionLog production, ItemCatalog items, SeededRandom random)
{
    /// <summary>From a chest, in blocks.</summary>
    public const int WorkDistance = 48;
    /// <summary>Why somebody waits when all is well.</summary>
    public const string GoalsReached = "Every stock goal is reached";

    /// <summary>Somebody made, gathered or earned some of an item.</summary>
    public event Action<Worker, StringName, int>? Made;

    private readonly DailyLife _dailyLife = new(buildings);
    private readonly Equipment _equipment = new(goals);
    private readonly Dictionary<string, Func<Worker, TownWork, ErrandChoice>> _specialJobs = [];

    public IBlockSpace Blocks => blocks;
    public Chests Chests => chests;
    public Machines Machines => machines;
    public ProductionLog Production => production;
    public ItemCatalog Items => items;
    public SeededRandom Random => random;

    /// <summary>A job from Jobs that isn't about stock goals.</summary>
    public void AddSpecialJob(string job, Func<Worker, TownWork, ErrandChoice> findErrand) => _specialJobs[job] = findErrand;

    /// <summary>For the town and for the villager.</summary>
    public void AddMade(Worker worker, StringName itemId, int count)
    {
        production.AddMade(itemId, count);
        worker.AddMade(itemId, count);
        Made?.Invoke(worker, itemId, count);
    }

    public bool IsUnlocked(Recipe recipe) => goals.IsRecipeUnlocked(recipe);

    /// <inheritdoc cref="StockGoals.HasEmptyGoal"/>
    public bool HasEmptyGoal(ItemDefinition item) => goals.HasEmptyGoal(item);

    public ErrandChoice FindErrand(Worker worker, Vector3I? bed)
    {
        _equipment.GiveUpUseless(worker);
        if (!worker.Load.IsEmpty)
        {
            return FindChest(worker, chest => chest.FreeSpace > 0) is Vector3I store
                ? new Errand("Carrying things to a chest", store, PutDown(worker, store), IsShared: true)
                : ErrandChoice.None("No chest with room in reach");
        }
        return _dailyLife.FindErrand(worker, this, bed) ?? _equipment.FindErrand(worker, this) ?? FindWork(worker);
    }

    private ErrandChoice FindWork(Worker worker)
    {
        if (worker.Job == Jobs.None)
            return ErrandChoice.None("Waiting for a job");
        if (_specialJobs.TryGetValue(worker.Job, out Func<Worker, TownWork, ErrandChoice>? findErrand))
            return findErrand(worker, this);
        List<Vector3I> workplaces = ListWorkplaces(worker.Walker.Cell);
        if (workplaces.Count == 0)
            return ErrandChoice.None("Needs a chest to work");
        Dictionary<string, string> obstacles = [];
        foreach (Duty duty in priorities.ListToDo(worker))
        {
            ErrandChoice choice = FindErrand(worker, duty, workplaces);
            if (choice.Errand is Errand errand)
            {
                worker.Obstacles = obstacles;
                if (priorities.ChoosesJob(worker))
                {
                    worker.TakeJobOfCrew(duty.Job);
                }
                return errand with { DutyId = duty.Id };
            }
            obstacles[duty.Id] = choice.Reason;
        }
        worker.Obstacles = obstacles;
        if (obstacles.Count > 0)
            return ErrandChoice.None(obstacles.Values.First());
        return ErrandChoice.None(worker.Job == Jobs.Builder ? "Nothing to build" : GoalsReached);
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
            // The one of the nearest chest is the most useful.
            reason = reason == "" ? choice.Reason : reason;
        }
        return ErrandChoice.None(reason);
    }

    /// <summary>Chests to work around, nearest first: without the ones that are close to another, where the search would find the same.</summary>
    private List<Vector3I> ListWorkplaces(Vector3I from)
    {
        List<Vector3I> workplaces = [];
        foreach (Vector3I chest in chests.All.Keys.OrderBy(position => (position - from).LengthSquared()))
        {
            if (workplaces.All(other => other.DistanceTo(chest) > WorkDistance / 2.0f))
            {
                workplaces.Add(chest);
            }
        }
        return workplaces;
    }

    /// <summary>The nearest block that nobody works on. Null if there's none in that distance.</summary>
    public Vector3I? FindNearest(Worker worker, Vector3I center, Func<BlockType, bool> isWanted, Func<Vector3I, bool>? isGood = null, int maxDistance = WorkDistance)
    {
        HashSet<BlockId> wanted = BlockRegistry.BlockTypes.Where(isWanted).Select(type => type.Id).ToHashSet();
        return BlockSearch.FindNearest(blocks, center, maxDistance, wanted, position => IsFree(worker, position) && (isGood?.Invoke(position) ?? true));
    }

    /// <summary>The nearest chest that this villager can get to. Null if none will do.</summary>
    public Vector3I? FindChest(Worker worker, Func<Chest, bool> willDo) =>
        chests.FindNearest(worker.Walker.Cell, (position, chest) => willDo(chest) && IsFree(worker, position));

    /// <summary>In all the chests that this villager can get to.</summary>
    public int CountInReach(Worker worker, ItemDefinition item) =>
        chests.All.Where(entry => IsFree(worker, entry.Key)).Sum(entry => entry.Value.CountOf(item));

    public Vector3I? FindStation(Worker worker, StringName blockKey) => ListStations(blockKey)
        .Where(position => IsFree(worker, position))
        .OrderBy(position => (position - worker.Walker.Cell).LengthSquared())
        .Cast<Vector3I?>()
        .FirstOrDefault();

    /// <summary>Why FindStation() has nothing.</summary>
    public string ExplainNoStation(Worker worker, StringName blockKey)
    {
        string station = BlockRegistry.GetByKey(blockKey).Name.ToLower();
        if (ListStations(blockKey).Any(worker.OutOfReach.Contains))
            return $"Can't get to the {station}";
        if (ListStations(blockKey).Any())
            return $"Somebody else is at the {station}";
        return buildings.FindType(blockKey) is BuildingType type ? $"No valid {type.Name.ToLower()} with {Words.WithArticle(station)}" : $"No {station}";
    }

    private IEnumerable<Vector3I> ListStations(StringName blockKey) =>
        buildings.FindType(blockKey) != null ? buildings.ListValid(blockKey) : fixtures.Find(blockKey);

    /// <summary>Nobody else works there, and this villager can get to it as far as they know.</summary>
    public bool IsFree(Worker worker, Vector3I target) => !claims.IsTaken(target) && !worker.OutOfReach.Contains(target);

    /// <summary>Where to stand to reach a block, the nearest to the origin first.</summary>
    /// <param name="reachSideways">1 is right beside it, never across a corner: there could be a wall between.</param>
    /// <param name="reachUp">How much higher than the feet the block can be.</param>
    public IEnumerable<Vector3I> ListCellsAround(Vector3I target, Vector3I origin, int reachSideways = 1, int reachUp = 1) =>
        (from x in Enumerable.Range(-reachSideways, 2 * reachSideways + 1)
         from z in Enumerable.Range(-reachSideways, 2 * reachSideways + 1)
         where Math.Abs(x) + Math.Abs(z) <= reachSideways
         from y in Enumerable.Range(-reachUp, reachUp + 2)
         let cell = target + new Vector3I(x, y, z)
         where grid.CanStand(cell) && !grid.IsWater(cell)
         orderby (cell - origin).LengthSquared()
         select cell).ToList();

    public DigStep Dig(Vector3I target, ToolStats tool, bool keepsDrops = true) =>
        new(target, tool, new BlockDigger(new BlockBreaker(), items, random, blocks.GetBlock), blocks, keepsDrops ? Collect : null);

    /// <summary>Into the worker's hands, and it counts as made. What the town has too much of is thrown away.</summary>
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
