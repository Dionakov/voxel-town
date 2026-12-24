using System.Collections.Generic;

namespace VoxelTown;

public enum WorkshopActivity
{
    /// <summary>Somebody is there.</summary>
    Working,
    /// <summary>Nobody is there, and that's fine: there is nothing more to make, or they are busy elsewhere.</summary>
    Quiet,
    /// <summary>Somebody would work there, but something is missing.</summary>
    Waiting,
    /// <summary>Nobody has the job.</summary>
    Empty,
}

/// <param name="Lines">Who does what, or why nobody does.</param>
/// <param name="Problem">What to do something about. Null when all is well.</param>
public sealed record WorkshopState(WorkshopActivity Activity, IReadOnlyList<string> Lines, string? Problem = null);
