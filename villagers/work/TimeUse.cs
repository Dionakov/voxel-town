using System;
using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

public enum Activity
{
    AtWork,
    OnTheWay,
    Waiting,
}

/// <summary>What the time of a job went to in the last minutes, in seconds. Older time counts less and less.</summary>
public readonly record struct TimeUse(double AtWork, double OnTheWay, double Waiting)
{
    /// <summary>After this long, a second counts for about a third.</summary>
    public const double FadingSeconds = 5.0 * 60.0;

    public double Total => AtWork + OnTheWay + Waiting;

    public TimeUse Add(Activity activity, double seconds)
    {
        double kept = Math.Exp(-seconds / FadingSeconds);
        return new TimeUse(
            AtWork * kept + (activity == Activity.AtWork ? seconds : 0.0),
            OnTheWay * kept + (activity == Activity.OnTheWay ? seconds : 0.0),
            Waiting * kept + (activity == Activity.Waiting ? seconds : 0.0));
    }

    /// <summary>From 0 to 1.</summary>
    public double GetShare(Activity activity) => Total <= 0.0 ? 0.0 : activity switch
    {
        Activity.AtWork => AtWork,
        Activity.OnTheWay => OnTheWay,
        _ => Waiting,
    } / Total;

    public static TimeUse Sum(IEnumerable<TimeUse> uses) =>
        uses.Aggregate(new TimeUse(), (sum, use) => new TimeUse(sum.AtWork + use.AtWork, sum.OnTheWay + use.OnTheWay, sum.Waiting + use.Waiting));
}
