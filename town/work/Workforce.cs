using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>
/// Counts the villagers in each job, and adds or removes one. It lets the player
/// think in numbers instead of names. Somebody with several jobs counts in each of them.
/// </summary>
public class Workforce(Villagers villagers)
{
    public int Count(string job) => WithJob(job).Count();

    public IReadOnlyList<Villager> List(string job) => WithJob(job).ToList();

    /// <summary>How everyone in this job spent their time, added together.</summary>
    public TimeUse SumTimeUse(string job) => TimeUse.Sum(WithJob(job).Select(villager => villager.Worker.TimeUse));

    /// <summary>Why someone in this job is idle now. Null if nobody is.</summary>
    public string? FindReasonToWait(string job) => WithJob(job).FirstOrDefault(villager => villager.Worker.IsIdle)?.Worker.Status;

    /// <summary>Gives the job to the best at it among those who have none. Returns false if every villager has a job.</summary>
    public bool Add(string job) => Set(WithJob(Jobs.None).MaxBy(villager => villager.Worker.Skills.GetStars(job)), job, isOn: true);

    /// <summary>Takes the job from the least skilled of those who have it. Returns false if nobody has it.</summary>
    public bool Remove(string job) => Set(WithJob(job).Reverse().MinBy(villager => villager.Worker.Skills.GetStars(job)), job, isOn: false);

    private IEnumerable<Villager> WithJob(string job) => villagers.All.Where(villager => villager.Worker.Jobs.Contains(job));

    private static bool Set(Villager? villager, string job, bool isOn)
    {
        villager?.Worker.SetJob(job, isOn);
        return villager != null;
    }
}
