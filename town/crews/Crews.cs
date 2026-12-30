using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Crews spare the player from choosing a job for each villager of a large town. The player puts people in a
/// crew, and the foreman of the crew moves them between its jobs.
/// </summary>
/// <param name="measureNeed">How much the town needs one more person in that job. 0 if the job has nothing to do.</param>
public class Crews(IReadOnlyList<CrewType> types, Villagers villagers, Priorities priorities, Func<string, double> measureNeed, SeededRandom random)
{
    /// <summary>How many villagers the town needs before the player can create crews.</summary>
    private const int VillagersNeeded = 8;
    private const string DataDir = "res://town/crews/data";
    /// <summary>How often a foreman may give someone another job. Only one person changes job each time.</summary>
    private const double SecondsBetweenOrders = 5.0;
    private const double SecondsPerVisit = 6.0;

    public IReadOnlyList<CrewType> Types => types;
    public bool IsOpen => villagers.Count >= VillagersNeeded;

    private double _secondsToOrders = SecondsBetweenOrders;

    public static IReadOnlyList<CrewType> LoadTypes() => DataFolder.Load<CrewType>(DataDir);

    /// <summary>The people of the crew, including the foreman.</summary>
    public IReadOnlyList<Villager> ListMembers(CrewType crew) => villagers.All.Where(villager => villager.Worker.CrewId == crew.Id).ToList();

    /// <summary>The crew that the villager is in, or else the one that does their job. Null for the other jobs.</summary>
    public CrewType? FindFor(Worker worker) =>
        types.FirstOrDefault(crew => crew.Id == worker.CrewId) ?? types.FirstOrDefault(crew => crew.Jobs.Contains(worker.Job));

    public Villager? FindForeman(CrewType crew) => ListMembers(crew).FirstOrDefault(IsForeman);

    public int CountForemen() => villagers.All.Count(IsForeman);

    public void Join(CrewType crew, Worker worker) =>
        worker.ChangeJob(ChooseJob(crew, crew.Jobs) ?? crew.Jobs[0], crew.Id);

    /// <summary>Puts the best of those who have no job in the crew. Returns false if every villager already has a job.</summary>
    public bool Add(CrewType crew)
    {
        string job = ChooseJob(crew, crew.Jobs) ?? crew.Jobs[0];
        if (villagers.All.Where(candidate => candidate.Worker.Job == Jobs.None).MaxBy(candidate => candidate.Worker.Skills.GetStars(job)) is not Villager villager)
            return false;
        villager.Worker.ChangeJob(job, crew.Id);
        return true;
    }

    /// <summary>Takes one person out of the crew and leaves them without a job. The foreman is the last one to go.</summary>
    public void Remove(CrewType crew) => ListMembers(crew).OrderByDescending(IsForeman).LastOrDefault()?.Worker.ChangeJob(Jobs.None);

    /// <summary>Makes someone the foreman. The previous foreman stays in the crew with an ordinary job.</summary>
    /// <param name="foreman">A member of the crew, or null for a crew without a foreman.</param>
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
        if (ChooseJob(crew, crew.Jobs.Where(other => other != worker.Job)) is string job)
        {
            idle.Where(other => other.Job != job).MaxBy(other => other.Skills.GetStars(job))!.ChangeJob(job, crew.Id);
        }
    }

    /// <summary>The job with the most work for each person who has it. Null if none of the jobs has anything to do.</summary>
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

    /// <summary>The errand of a foreman: visit a random member of the crew.</summary>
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
