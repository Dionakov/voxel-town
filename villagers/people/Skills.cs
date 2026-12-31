using System;
using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>
/// How good a villager is at each job, from 0 to 5 stars. They earn stars by working, and never lose any. Whoever has
/// 5 stars is a master.
/// </summary>
/// <param name="starsOnArrival">The stars that they brought along, by job. A job that isn't in it has none.</param>
public class Skills(IReadOnlyDictionary<string, int> starsOnArrival)
{
    public const int MaxStars = 5;
    public const double SecondsPerStar = 30.0 * 60.0;
    private const double SpeedPerStar = 0.1;
    private const double MasterBonus = 0.2;

    /// <summary>Raised with the job when the villager earns their last star.</summary>
    public event Action<string>? BecameMaster;

    /// <summary>How long they have worked in each job since they arrived, in seconds.</summary>
    private readonly Dictionary<string, double> _practice = [];

    /// <summary>The first job that they mastered. Null for somebody who isn't a master.</summary>
    public string? MasteredJob { get; private set; } = starsOnArrival.Keys.FirstOrDefault(job => starsOnArrival[job] == MaxStars);

    public int GetStars(string job) =>
        Math.Min(starsOnArrival.GetValueOrDefault(job) + (int)(_practice.GetValueOrDefault(job) / SecondsPerStar), MaxStars);

    /// <summary>The jobs in which they have stars, best one first.</summary>
    public IReadOnlyList<string> ListJobs() =>
        starsOnArrival.Keys.Union(_practice.Keys).Where(job => GetStars(job) > 0).OrderByDescending(GetStars).ThenBy(job => job).ToList();

    /// <summary>1 for a beginner. A higher number is faster.</summary>
    public double GetSpeedRatio(string job)
    {
        int stars = GetStars(job);
        return 1.0 + stars * SpeedPerStar + (stars == MaxStars ? MasterBonus : 0.0);
    }

    public void Practice(string job, double seconds)
    {
        int before = GetStars(job);
        _practice[job] = _practice.GetValueOrDefault(job) + seconds;
        if (before < MaxStars && GetStars(job) == MaxStars)
        {
            MasteredJob ??= job;
            BecameMaster?.Invoke(job);
        }
    }

    public IReadOnlyDictionary<string, double> GetState() => _practice.ToDictionary();

    public void Restore(IReadOnlyDictionary<string, double> practice)
    {
        foreach ((string job, double seconds) in practice)
        {
            _practice[job] = seconds;
        }
        MasteredJob = ListJobs().FirstOrDefault(job => GetStars(job) == MaxStars);
    }
}
