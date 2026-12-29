using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Says who works at a station, or why nobody does.</summary>
public class Workshops(StockGoals goals, Villagers villagers)
{
    /// <summary>The state of a station. Null for a block where nobody works, such as a bed.</summary>
    public WorkshopState? Inspect(Vector3I station, StringName blockKey)
    {
        List<string> jobs = goals.Tasks.OfType<CraftTask>().Where(task => task.Station == blockKey).Select(task => task.Job).Distinct().ToList();
        if (jobs.Count == 0)
            return null;
        List<Villager> present = villagers.All.Where(villager => villager.Worker.Target == station).ToList();
        if (present.Count > 0)
            return new WorkshopState(WorkshopActivity.Working, present.Select(Describe).ToList());
        List<Villager> absent = villagers.All.Where(villager => villager.Worker.Jobs.Intersect(jobs).Any()).ToList();
        if (absent.Count == 0)
        {
            string problem = $"Nobody has the job of {string.Join(" or ", jobs).ToLower()}";
            return new WorkshopState(WorkshopActivity.Empty, [problem], problem);
        }
        List<string> lines = absent.Select(Describe).ToList();
        bool isStopped = absent.All(villager => villager.Worker.IsIdle && villager.Worker.Status != TownWork.GoalsReached);
        return isStopped
            ? new WorkshopState(WorkshopActivity.Waiting, lines, absent[0].Worker.Status)
            : new WorkshopState(WorkshopActivity.Quiet, lines);
    }

    private static string Describe(Villager villager) => $"{villager.Person.Name}: {villager.Worker.Status}";
}
