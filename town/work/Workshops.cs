using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Says who works at a station, or why nobody does.</summary>
public class Workshops(StockGoals goals, Villagers villagers)
{
    /// <summary>One line each. None for a station where nobody works, such as a bed.</summary>
    public IReadOnlyList<string> Describe(Vector3I station, StringName blockKey)
    {
        List<string> jobs = goals.Tasks.OfType<CraftTask>().Where(task => task.Station == blockKey).Select(task => task.Job).Distinct().ToList();
        if (jobs.Count == 0)
            return [];
        List<Villager> present = villagers.All.Where(villager => villager.Worker.Target == station).ToList();
        if (present.Count > 0)
            return present.Select(Describe).ToList();
        List<Villager> idle = villagers.All.Where(villager => jobs.Contains(villager.Worker.Job)).ToList();
        return idle.Count > 0 ? idle.Select(Describe).ToList() : [$"Nobody has the job of {string.Join(" or ", jobs).ToLower()}"];
    }

    private static string Describe(Villager villager) => $"{villager.Person.Name}: {villager.Worker.Status}";
}
