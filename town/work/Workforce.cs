using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>
/// Counts the villagers in each job, and adds or removes one. It lets the player
/// think in numbers instead of names.
/// </summary>
public class Workforce(Villagers villagers)
{
    public int Count(string job) => WithJob(job).Count();

    /// <summary>How everyone in this job spent their time, added together.</summary>
    public TimeUse SumTimeUse(string job) => TimeUse.Sum(WithJob(job).Select(villager => villager.Worker.TimeUse));

    /// <summary>Why someone in this job is idle now. Null if nobody is.</summary>
    public string? FindReasonToWait(string job) => WithJob(job).FirstOrDefault(villager => villager.Worker.IsIdle)?.Worker.Status;

    /// <summary>Gives the job to a villager who has none. Returns false if every villager has a job.</summary>
    public bool Add(string job) => Move(WithJob(Jobs.None).FirstOrDefault(), job);

    /// <summary>Takes the job from the last villager in the list who has it. Returns false if nobody has it.</summary>
    public bool Remove(string job) => Move(WithJob(job).LastOrDefault(), Jobs.None);

    private IEnumerable<Villager> WithJob(string job) => villagers.All.Where(villager => villager.Worker.Job == job);

    private static bool Move(Villager? villager, string job)
    {
        villager?.Worker.ChangeJob(job);
        return villager != null;
    }
}
