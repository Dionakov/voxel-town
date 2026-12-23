using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>How much of each good the town should keep, and so what there is to do.</summary>
public class StockGoals
{
    private const string DataDir = "res://town/work/data";

    private readonly Chests _chests;
    private readonly ItemCatalog _items;
    private readonly Dictionary<string, int> _goals;

    public IReadOnlyList<WorkTask> Tasks { get; }
    /// <summary>What the player can choose for a villager: the special jobs, then the trades in the order of their tasks.</summary>
    public IReadOnlyList<string> Jobs { get; }

    public StockGoals(IEnumerable<WorkTask> tasks, Chests chests, ItemCatalog items)
    {
        Tasks = tasks.OrderBy(task => task.Order).ToList();
        _chests = chests;
        _items = items;
        Jobs = [VoxelTown.Jobs.None, VoxelTown.Jobs.Any, VoxelTown.Jobs.Builder, .. Tasks.Select(task => task.Job).Distinct()];
        _goals = Tasks.ToDictionary(task => task.Id, task => task.DefaultGoal);
    }

    public static IReadOnlyList<WorkTask> LoadTasks() => ResourceLoader.ListDirectory(DataDir)
        .Where(file => file.EndsWith(".tres"))
        .Select(file => GD.Load<WorkTask>($"{DataDir}/{file}"))
        .ToList();

    public int GetGoal(WorkTask task) => _goals[task.Id];

    public void SetGoal(WorkTask task, int goal) => _goals[task.Id] = Math.Max(goal, 0);

    public int CountStock(WorkTask task) => task.OutputItemIds.Sum(itemId => _chests.CountOf(_items.Get(itemId)));

    /// <summary>The tasks below their goal, the emptiest stock first.</summary>
    /// <param name="job">A trade, or Jobs.Any for all of them.</param>
    public List<WorkTask> ListTasksToDo(string job) => Tasks
        .Where(task => (job == VoxelTown.Jobs.Any || task.Job == job) && CountStock(task) < GetGoal(task))
        .OrderBy(task => (double)CountStock(task) / GetGoal(task))
        .ToList();

    public GoalsState GetState() => new(_goals.ToDictionary());

    public void Restore(GoalsState state)
    {
        foreach (WorkTask task in Tasks)
        {
            SetGoal(task, state.Goals.GetValueOrDefault(task.Id, task.DefaultGoal));
        }
    }
}
