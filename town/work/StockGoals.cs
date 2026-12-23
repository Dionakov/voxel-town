using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>How much of each good the town should keep, and so what there is to do.</summary>
public class StockGoals
{
    /// <summary>Of each thing that comes along with the work and has no goal, such as fiber and seeds.</summary>
    private const int MaxByproducts = 100;
    private const string DataDir = "res://town/work/data";

    private readonly Chests _chests;
    private readonly ItemCatalog _items;
    private readonly IReadOnlyList<WorkTask> _allTasks;
    private readonly Dictionary<string, int> _goals;

    /// <summary>Nobody makes what the player can't make yet.</summary>
    public Func<Recipe, bool> IsRecipeUnlocked { get; set; } = _ => true;
    /// <summary>The tasks whose goal the player chooses.</summary>
    public IReadOnlyList<WorkTask> Tasks => _allTasks.Where(task => !task.IsOnlyForSites && task.IsUnlocked(IsRecipeUnlocked)).ToList();
    /// <summary>What the player can choose for a villager: the special jobs, then the trades in the order of their tasks.</summary>
    public IReadOnlyList<string> Jobs =>
        [VoxelTown.Jobs.None, VoxelTown.Jobs.Any, VoxelTown.Jobs.Builder, .. Tasks.Select(task => task.Job).Distinct()];

    public StockGoals(IEnumerable<WorkTask> tasks, Chests chests, ItemCatalog items)
    {
        _allTasks = tasks.OrderBy(task => task.Order).ToList();
        _chests = chests;
        _items = items;
        _goals = _allTasks.ToDictionary(task => task.Id, task => task.DefaultGoal);
    }

    public static IReadOnlyList<WorkTask> LoadTasks() => DataFolder.Load<WorkTask>(DataDir);

    public int GetGoal(WorkTask task) => _goals[task.Id];

    /// <summary>0 without one.</summary>
    public int GetGoal(ItemDefinition item) => ListTasksFor(item).Select(GetGoal).DefaultIfEmpty(0).Max();

    public void SetGoal(WorkTask task, int goal) => _goals[task.Id] = Math.Max(goal, 0);

    public int CountStock(WorkTask task) => task.OutputItemIds.Sum(itemId => _chests.CountOf(_items.Get(itemId)));

    /// <summary>What the construction sites wait for doesn't count.</summary>
    public bool IsBelowGoal(WorkTask task) => CountStock(task) < GetGoal(task);

    /// <summary>False for byproducts that would only fill the chests.</summary>
    public bool IsWorthKeeping(ItemDefinition item) => _chests.CountOf(item) < MaxByproducts || ListTasksFor(item).Any();

    /// <summary>The goal for that item, or how much is enough of a byproduct.</summary>
    public int CountWorthKeeping(ItemDefinition item) => ListTasksFor(item).Select(GetGoal).DefaultIfEmpty(MaxByproducts).Max();

    private IEnumerable<WorkTask> ListTasksFor(ItemDefinition item) => _allTasks.Where(task => task.OutputItemIds.Contains(item.Id));

    /// <summary>The tasks below their goal, the emptiest stock first.</summary>
    /// <param name="job">A trade, or Jobs.Any for all of them.</param>
    /// <param name="missing">What the construction sites wait for, on top of the goals.</param>
    public List<WorkTask> ListTasksToDo(string job, IReadOnlyDictionary<ItemDefinition, int> missing) =>
        ListShortages(job, missing).OrderByDescending(shortage => shortage.Share).Select(shortage => shortage.Task).ToList();

    /// <summary>0 when every goal of that job is reached, and 1 for each of its goods that the town has nothing of.</summary>
    public double MeasureNeed(string job, IReadOnlyDictionary<ItemDefinition, int> missing) =>
        ListShortages(job, missing).Sum(shortage => shortage.Share);

    /// <summary>Which part of the goal isn't there, for each task below its goal.</summary>
    private IEnumerable<(WorkTask Task, double Share)> ListShortages(string job, IReadOnlyDictionary<ItemDefinition, int> missing) =>
        from task in _allTasks
        where job == VoxelTown.Jobs.Any || task.Job == job
        where task.IsUnlocked(IsRecipeUnlocked)
        let stock = CountStock(task)
        let wanted = GetGoal(task) + task.OutputItemIds.Sum(itemId => missing.GetValueOrDefault(_items.Get(itemId)))
        where stock < wanted
        select (task, 1.0 - (double)stock / wanted);

    /// <summary>The tool that makes a job faster. None for somebody who helps everywhere: they would change it all the time.</summary>
    public ToolKind GetToolKind(string job) => job == VoxelTown.Jobs.Builder
        ? BuildWork.ToolKind
        : _allTasks.Where(task => task.Job == job).Select(task => task.ToolKind).FirstOrDefault(kind => kind != ToolKind.None);

    public GoalsState GetState() => new(_goals.ToDictionary());

    public void Restore(GoalsState state)
    {
        foreach (WorkTask task in _allTasks.Where(task => !task.IsOnlyForSites))
        {
            SetGoal(task, state.Goals.GetValueOrDefault(task.Id, task.DefaultGoal));
        }
    }
}
