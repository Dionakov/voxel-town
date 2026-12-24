using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// For a town too large to give everybody a job: the player puts people in a crew, and its foreman moves
/// them between the jobs of the crew.
/// </summary>
/// <param name="measureNeed">How much the town needs somebody with that job. 0 when there's nothing to do.</param>
public class Crews(IReadOnlyList<CrewType> types, Villagers villagers, Priorities priorities, Func<string, double> measureNeed, SeededRandom random)
{
    /// <summary>In the town, before there can be crews.</summary>
    public const int VillagersNeeded = 8;
    private const string DataDir = "res://town/crews/data";
    /// <summary>Each time, a foreman gives another job to one person at most.</summary>
    private const double SecondsBetweenOrders = 5.0;
    private const double SecondsPerVisit = 6.0;

    public IReadOnlyList<CrewType> Types => types;
    public bool IsOpen => villagers.Count >= VillagersNeeded;

    private double _secondsToOrders = SecondsBetweenOrders;

    public static IReadOnlyList<CrewType> LoadTypes() => DataFolder.Load<CrewType>(DataDir);

    /// <summary>With the foreman.</summary>
    public IReadOnlyList<Villager> ListMembers(CrewType crew) => villagers.All.Where(villager => villager.Worker.CrewId == crew.Id).ToList();

    public Villager? FindForeman(CrewType crew) => ListMembers(crew).FirstOrDefault(IsForeman);

    public int CountForemen() => villagers.All.Count(IsForeman);

    public void Join(CrewType crew, Worker worker) =>
        worker.ChangeJob(ChooseJob(crew, crew.Jobs) ?? crew.Jobs[0], crew.Id);

    /// <summary>Puts somebody without a job in the crew. Returns false if everybody has one.</summary>
    public bool Add(CrewType crew)
    {
        if (villagers.All.FirstOrDefault(villager => villager.Worker.Job == Jobs.None) is not Villager villager)
            return false;
        Join(crew, villager.Worker);
        return true;
    }

    /// <summary>Takes the last one out, the foreman after all the others. They have no job then.</summary>
    public void Remove(CrewType crew) => ListMembers(crew).OrderByDescending(IsForeman).LastOrDefault()?.Worker.ChangeJob(Jobs.None);

    /// <summary>The previous foreman stays in the crew.</summary>
    /// <param name="foreman">From the crew. Null for nobody.</param>
    public void ChooseForeman(CrewType crew, Villager? foreman)
    {
        Villager? previous = FindForeman(crew);
        if (previous == foreman)
            return;
        if (previous != null)
        {
            Join(crew, previous.Worker);
        }
        foreman?.Worker.ChangeJob(Jobs.Foreman, crew.Id);
    }

    public void Tick(double delta)
    {
        _secondsToOrders -= delta;
        if (_secondsToOrders > 0.0)
            return;
        _secondsToOrders = SecondsBetweenOrders;
        foreach (CrewType crew in types.Where(crew => FindForeman(crew) != null))
        {
            GiveOrder(crew);
        }
    }

    private void GiveOrder(CrewType crew)
    {
        List<Worker> idle = ListMembers(crew).Select(villager => villager.Worker).Where(worker => worker.IsIdle && worker.Job != Jobs.Foreman && !priorities.ChoosesJob(worker)).ToList();
        if (idle.Count == 0)
            return;
        Worker worker = idle[random.NextInt(0, idle.Count - 1)];
        if (ChooseJob(crew, crew.Jobs.Where(job => job != worker.Job)) is string job)
        {
            worker.ChangeJob(job, crew.Id);
        }
    }

    /// <summary>The one with the most to do for each person who has it. Null if there's nothing to do.</summary>
    private string? ChooseJob(CrewType crew, IEnumerable<string> jobs)
    {
        ILookup<string, Villager> staff = ListMembers(crew).ToLookup(villager => villager.Worker.Job);
        return jobs
            .Select(job => (Name: job, Need: measureNeed(job) / (staff[job].Count() + 1)))
            .Where(job => job.Need > 0.0)
            .OrderByDescending(job => job.Need)
            .Select(job => job.Name)
            .FirstOrDefault();
    }

    /// <summary>What a foreman does: goes from one person of the crew to another.</summary>
    public ErrandChoice FindRound(Worker foreman, TownWork work)
    {
        List<Villager> crew = villagers.All.Where(villager => villager.Worker != foreman && villager.Worker.CrewId == foreman.CrewId).ToList();
        if (crew.Count == 0)
            return ErrandChoice.None("Waiting for people in the crew");
        Villager visited = crew[random.NextInt(0, crew.Count - 1)];
        return new Errand($"Checking on {visited.Person.Name}", visited.Cell, Visit(foreman, work, visited), IsShared: true);
    }

    private static IEnumerable<Step> Visit(Worker foreman, TownWork work, Villager visited)
    {
        yield return new GoStep(visited.Cell, work.ListCellsAround(visited.Cell, foreman.Walker.Cell, reachSideways: 2));
        yield return new WorkStep(visited.Cell + Vector3I.Up, SecondsPerVisit);
    }

    private static bool IsForeman(Villager villager) => villager.Worker.Job == Jobs.Foreman;
}
