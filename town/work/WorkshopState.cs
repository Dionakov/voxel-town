using System.Collections.Generic;

namespace VoxelTown;

public enum WorkshopActivity
{
    /// <summary>Somebody is working there.</summary>
    Working,
    /// <summary>Nobody is working there, and nothing is wrong: the goal is reached, or the workers are busy elsewhere.</summary>
    Quiet,
    /// <summary>The workers are idle because something is missing.</summary>
    Waiting,
    /// <summary>No villager has the job that uses this station.</summary>
    Empty,
}

/// <param name="Lines">What each worker is doing, or why there is nobody.</param>
/// <param name="Problem">What the player should fix. Null if nothing is wrong.</param>
public sealed record WorkshopState(WorkshopActivity Activity, IReadOnlyList<string> Lines, string? Problem = null);
