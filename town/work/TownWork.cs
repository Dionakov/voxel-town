using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Finds what each villager does next: put down what they carry, then their needs, then a tool and a cart, then their job.</summary>
public class TownWork(IBlockSpace blocks, WalkGrid grid, Fixtures fixtures, BuildingInspector buildings, Machines machines, Chests chests, StockGoals goals, Claims claims, BuildWork building, Crews crews, Sales sales, ProductionLog production, ItemCatalog items, SeededRandom random)
{
    /// <summary>From a chest, in blocks.</summary>
    public const int WorkDistance = 48;
    /// <summary>Why somebody waits when all is well.</summary>
    public const string GoalsReached = "Every stock goal is reached";
    private static readonly StringName BedKey = "bed";
    private const double SecondsPerMeal = 2.0;
    private const double SleepSeconds = 45.0;

    public IBlockSpace Blocks => blocks;
    public Chests Chests => chests;
    public Machines Machines => machines;
    public ProductionLog Production => production;
    public ItemCatalog Items => items;
    public SeededRandom Random => random;

    /// <summary>What a carrier does, once there can be other towns.</summary>
    public Func<Worker, TownWork, ErrandChoice> FindTrip { get; set; } = (_, _) => ErrandChoice.None("There is no other town");

    public bool IsUnlocked(Recipe recipe) => goals.IsRecipeUnlocked(recipe);

    public ErrandChoice FindErrand(Worker worker, Vector3I? bed)
    {
        if (worker.Tool != null && !IsUseful(worker.Tool, worker))
        {
            worker.ChangeTool(null);
        }
        if (worker.Cart != null && worker.Job == Jobs.None)
        {
            worker.ChangeCart(null);
        }
        if (!worker.Load.IsEmpty)
        {
            return FindChest(worker, chest => chest.FreeSpace > 0) is Vector3I store
                ? new Errand("Carrying things to a chest", store, PutDown(worker, store), IsShared: true)
                : ErrandChoice.None("No chest with room in reach");
        }
        if (worker.Needs.IsHungry && FindChest(worker, chest => FindMeal(chest) != null) is Vector3I larder)
            return new Errand("Eating", larder, Eat(worker, larder), IsShared: true, IsPersonal: true);
        if (worker.Needs.IsTired && bed is Vector3I ownBed && IsFree(worker, ownBed))
            return new Errand("Sleeping", ownBed, Sleep(worker, ownBed), IsPersonal: true);
        if (FindToolErrand(worker) is Errand toolErrand)
            return toolErrand;
        if (FindCartErrand(worker) is Errand cartErrand)
            return cartErrand;
        return FindWork(worker);
    }

    /// <summary>In a crew, people keep their tool for a job without one: they often come back. Otherwise somebody else needs it.</summary>
    private bool IsUseful(ItemDefinition tool, Worker worker)
    {
        ToolKind kind = goals.GetToolKind(worker.Job);
        return tool.Tool!.Kind == kind || (kind == ToolKind.None && worker.CrewId != null);
    }

    /// <summary>Null when they have the best tool for their job that the town can give.</summary>
    private Errand? FindToolErrand(Worker worker)
    {
        ToolKind kind = goals.GetToolKind(worker.Job);
        return kind != ToolKind.None && FindChest(worker, chest => FindBetterTool(worker, kind, chest) != null) is Vector3I toolbox
            ? new Errand("Fetching a tool", toolbox, FetchTool(worker, kind, toolbox), IsShared: true)
            : null;
    }

    /// <summary>Null when they have a cart, or when there's none to take.</summary>
    private Errand? FindCartErrand(Worker worker) =>
        worker.Cart == null && worker.Job is not (Jobs.None or Jobs.Foreman) && FindChest(worker, chest => FindCart(chest) != null) is Vector3I store
            ? new Errand("Fetching a cart", store, FetchCart(worker, store), IsShared: true)
            : null;

    private static ItemDefinition? FindCart(Chest chest) => chest.Counts.Keys.FirstOrDefault(item => item.CartCapacity > 0);

    private static ItemDefinition? FindBetterTool(Worker worker, ToolKind kind, Chest chest) => chest.Counts.Keys
        .Where(item => item.Tool is ToolStats tool && tool.Kind == kind && tool.Speed > worker.GetToolSpeed(kind))
        .MaxBy(item => item.Tool!.Speed);

    private ErrandChoice FindWork(Worker worker)
    {
        if (worker.Job == Jobs.None)
            return ErrandChoice.None("Waiting for a job");
        if (worker.Job == Jobs.Foreman)
            return crews.FindRound(worker, this);
        if (worker.Job == Jobs.Carrier)
            return FindTrip(worker, this);
        if (worker.Job == Jobs.Merchant)
            return sales.FindErrand(worker, this);
        List<Vector3I> workplaces = ListWorkplaces(worker.Walker.Cell);
        if (workplaces.Count == 0)
            return ErrandChoice.None("Needs a chest to work");
        if (worker.Job is Jobs.Builder or Jobs.Any)
        {
            ErrandChoice toBuild = building.FindErrand(worker, this);
            if (toBuild.Errand != null || worker.Job == Jobs.Builder)
                return toBuild;
        }
        List<WorkTask> tasks = goals.ListTasksToDo(worker.Job, building.CountMissing());
        if (tasks.Count == 0)
            return ErrandChoice.None(GoalsReached);
        List<ErrandChoice> choices = [];
        foreach ((WorkTask task, Vector3I chest) in tasks.SelectMany(_ => workplaces, (task, chest) => (task, chest)))
        {
            ErrandChoice choice = task.FindErrand(worker, this, chest);
            if (choice.Errand != null)
                return choice;
            choices.Add(choice);
        }
        return choices[0];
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

    private bool IsFree(Worker worker, Vector3I target) => !claims.IsTaken(target) && !worker.OutOfReach.Contains(target);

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
            production.AddMade(stack.Item.Id, stack.Count);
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

    private IEnumerable<Step> FetchTool(Worker worker, ToolKind kind, Vector3I position)
    {
        yield return new GoStep(position, ListCellsAround(position, worker.Walker.Cell));
        yield return new WorkStep(position, seconds: 0.5);
        if (chests.Find(position) is Chest chest && FindBetterTool(worker, kind, chest) is ItemDefinition tool)
        {
            chest.Take(tool, 1);
            worker.ChangeTool(tool);
        }
    }

    private IEnumerable<Step> FetchCart(Worker worker, Vector3I position)
    {
        yield return new GoStep(position, ListCellsAround(position, worker.Walker.Cell));
        yield return new WorkStep(position, seconds: 0.5);
        if (chests.Find(position) is Chest chest && FindCart(chest) is ItemDefinition cart)
        {
            chest.Take(cart, 1);
            worker.ChangeCart(cart);
        }
    }

    private IEnumerable<Step> Eat(Worker worker, Vector3I position)
    {
        yield return new GoStep(position, ListCellsAround(position, worker.Walker.Cell));
        while (chests.Find(position) is Chest chest && FindMeal(chest) is ItemDefinition meal && worker.Needs.Food + meal.Food <= Needs.Max)
        {
            chest.Take(meal, 1);
            production.AddUsed(meal.Id, 1);
            yield return new WorkStep(position, SecondsPerMeal);
            worker.Needs.Eat(meal.Food);
        }
    }

    private IEnumerable<Step> Sleep(Worker worker, Vector3I bed)
    {
        yield return new GoStep(bed, ListCellsAround(bed, worker.Walker.Cell));
        yield return new WorkStep(bed, SleepSeconds, isResting: true);
        worker.Needs.Sleep(isComfortable: buildings.Inspect(bed, BedKey)?.IsComfortable ?? false);
    }

    /// <summary>The most filling one. Null if there's nothing to eat.</summary>
    private static ItemDefinition? FindMeal(Chest chest) =>
        chest.Counts.Keys.Where(item => item.Food > 0.0).MaxBy(item => item.Food);
}
