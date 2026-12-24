using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>How many villagers have each job, for a player who thinks in numbers instead of names.</summary>
public class Workforce(Villagers villagers)
{
    public int Count(string job) => WithJob(job).Count();

    /// <summary>Of everybody who has the job.</summary>
    public TimeUse SumTimeUse(string job) => TimeUse.Sum(WithJob(job).Select(villager => villager.Worker.TimeUse));

    /// <summary>Why somebody with the job does nothing now. Null when nobody waits.</summary>
    public string? FindReasonToWait(string job) => WithJob(job).FirstOrDefault(villager => villager.Worker.IsIdle)?.Worker.Status;

    /// <summary>Gives the job to somebody without one. Returns false if everybody has a job.</summary>
    public bool Add(string job) => Move(WithJob(Jobs.None).FirstOrDefault(), job);

    /// <summary>Takes the job from the last one who has it. Returns false if nobody has.</summary>
    public bool Remove(string job) => Move(WithJob(job).LastOrDefault(), Jobs.None);

    private IEnumerable<Villager> WithJob(string job) => villagers.All.Where(villager => villager.Worker.Job == job);

    private static bool Move(Villager? villager, string job)
    {
        villager?.Worker.ChangeJob(job);
        return villager != null;
    }
}
