using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>How much of each item the town should keep in its chests. What is missing is work for the villagers.</summary>
public class StockGoals
{
    /// <summary>How much one click changes a goal.</summary>
    public const int GoalStep = 10;
    /// <summary>
    /// How many to keep of each byproduct. Byproducts are items without a goal that come along with other
    /// work, such as fiber and seeds.
    /// </summary>
    private const int MaxByproducts = 100;
    private const string DataDir = "res://town/work/data";

    private readonly Chests _chests;
    private readonly ItemCatalog _items;
    private readonly IReadOnlyList<WorkTask> _allTasks;
    private readonly Func<int> _countVillagers;
    /// <summary>The goals that the player set, by task id. Every other goal is suggested from the size of the town.</summary>
    private readonly Dictionary<string, int> _chosen = [];

    /// <summary>Whether the player has unlocked this recipe. Villagers can't use the recipes that are still locked.</summary>
    public Func<Recipe, bool> IsRecipeUnlocked { get; set; } = recipe => recipe.Improves == null;
    /// <summary>Whether there is another town to bring goods to.</summary>
    public Func<bool> HasNeighbours { get; set; } = () => false;
    /// <summary>The tasks whose goal the player can set.</summary>
    public IReadOnlyList<WorkTask> Tasks => _allTasks.Where(task => !task.IsOnlyForSites && task.IsUnlocked(IsRecipeUnlocked)).ToList();
    /// <summary>
    /// The jobs that the player can give to a villager: the special ones first, then
    /// those of the tasks, in task order.
    /// </summary>
    public IReadOnlyList<string> Jobs =>
        [VoxelTown.Jobs.None, VoxelTown.Jobs.Any, VoxelTown.Jobs.Builder, VoxelTown.Jobs.Merchant, .. ListCarriers(), .. Tasks.Select(task => task.Job).Distinct()];

    private IEnumerable<string> ListCarriers() => HasNeighbours() ? [VoxelTown.Jobs.Carrier] : [];

    public StockGoals(IEnumerable<WorkTask> tasks, Chests chests, ItemCatalog items, Func<int> countVillagers)
    {
        _allTasks = tasks.OrderBy(task => task.Order).ToList();
        _chests = chests;
        _items = items;
        _countVillagers = countVillagers;
    }

    public static IReadOnlyList<WorkTask> LoadTasks() => DataFolder.Load<WorkTask>(DataDir);

    public int GetGoal(WorkTask task) => _chosen.TryGetValue(task.Id, out int goal) ? goal : SuggestGoal(task);

    /// <summary>The goal that grows with the number of villagers, rounded up to a multiple of GoalStep.</summary>
    private int SuggestGoal(WorkTask task) =>
        Math.Max(task.DefaultGoal, Mathf.CeilToInt(task.GoalPerVillager * _countVillagers() / GoalStep) * GoalStep);

    /// <summary>The goal for this item. 0 if it has none.</summary>
    public int GetGoal(ItemDefinition item) => ListTasksFor(item).Select(GetGoal).DefaultIfEmpty(0).Max();

    /// <summary>Whether villagers could make this item, but don't because its goal is 0.</summary>
    public bool HasEmptyGoal(ItemDefinition item) => ListTasksFor(item).Any() && GetGoal(item) == 0;

    /// <summary>Sets a goal that no longer grows with the town.</summary>
    public void SetGoal(WorkTask task, int goal) => _chosen[task.Id] = Math.Max(goal, 0);

    public bool IsChosen(WorkTask task) => _chosen.ContainsKey(task.Id);

    /// <summary>Goes back to the suggested goal, which grows with the town.</summary>
    public void ForgetGoal(WorkTask task) => _chosen.Remove(task.Id);

    public int CountStock(WorkTask task) => task.OutputItemIds.Sum(itemId => _chests.CountOf(_items.Get(itemId)));

    /// <summary>Whether the stock is below the goal. The items that construction sites need are not counted.</summary>
    public bool IsBelowGoal(WorkTask task) => CountStock(task) < GetGoal(task);

    /// <summary>False for a byproduct that the town already has enough of.</summary>
    public bool IsWorthKeeping(ItemDefinition item) => _chests.CountOf(item) < MaxByproducts || ListTasksFor(item).Any();

    /// <summary>How many of this item the town wants to keep: its goal, or MaxByproducts for a byproduct.</summary>
    public int CountWorthKeeping(ItemDefinition item) => ListTasksFor(item).Select(GetGoal).DefaultIfEmpty(MaxByproducts).Max();

    private IEnumerable<WorkTask> ListTasksFor(ItemDefinition item) => _allTasks.Where(task => task.OutputItemIds.Contains(item.Id));

    /// <summary>One duty for each unlocked task, in task order.</summary>
    /// <param name="missing">The items that construction sites still need. They are added to the goals.</param>
    public List<Duty> ListDuties(IReadOnlyDictionary<ItemDefinition, int> missing) => (
        from task in _allTasks
        where task.IsUnlocked(IsRecipeUnlocked)
        let wanted = GetGoal(task) + task.OutputItemIds.Sum(itemId => missing.GetValueOrDefault(_items.Get(itemId)))
        select new Duty(task.Id, task.Name, task.Job, task, CountStock(task), wanted)).ToList();

    /// <summary>
    /// How much work a job has: the sum of the shortages of its goods. 0 if all its goals are reached. Each good
    /// that the town has none of adds 1.
    /// </summary>
    public double MeasureNeed(string job, IReadOnlyDictionary<ItemDefinition, int> missing) =>
        ListDuties(missing).Where(duty => duty.Job == job).Sum(duty => duty.Shortage);

    /// <summary>
    /// The kind of tool that makes a job faster. None for people who help everywhere, because they
    /// would change tools all the time.
    /// </summary>
    public ToolKind GetToolKind(string job) => job == VoxelTown.Jobs.Builder
        ? BuildWork.ToolKind
        : _allTasks.Where(task => task.Job == job).Select(task => task.ToolKind).FirstOrDefault(kind => kind != ToolKind.None);

    public GoalsState GetState() => new(_chosen.ToDictionary());

    public void Restore(GoalsState state)
    {
        // Older saves contain every goal, even those that the player never changed. A goal equal to the
        // default is taken as unchanged.
        foreach (WorkTask task in _allTasks.Where(task => state.Goals.GetValueOrDefault(task.Id, task.DefaultGoal) != task.DefaultGoal))
        {
            SetGoal(task, state.Goals[task.Id]);
        }
    }
}
