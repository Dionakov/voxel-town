using System;
using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>Tells when a construction site stops because it needs the player. It tells it only once, until the site goes on.</summary>
public class SiteWatch(ConstructionSites sites, SiteSupplies supplies)
{
    private const double SecondsBetweenChecks = 2.0;

    /// <summary>Raised with the name of the site and what it waits for.</summary>
    public event Action<string, string>? Stopped;

    private double _secondsToCheck = SecondsBetweenChecks;
    private HashSet<object> _stopped = [];

    public void Tick(double delta)
    {
        _secondsToCheck -= delta;
        if (_secondsToCheck > 0.0)
            return;
        _secondsToCheck = SecondsBetweenChecks;
        Check();
    }

    private void Check()
    {
        // A road is made of many sites with the same name, which count as one.
        List<(object Id, string Name, string Reason)> stopped = sites.All
            .Select(site => (Id: site.IsRoad ? (object)site.Design.Name : site, site.Design.Name, Reason: supplies.ExplainStop(site)))
            .Where(entry => entry.Reason != null)
            .Select(entry => (entry.Id, entry.Name, entry.Reason!))
            .DistinctBy(entry => entry.Id)
            .ToList();
        foreach ((object _, string name, string reason) in stopped.Where(entry => !_stopped.Contains(entry.Id)))
        {
            Stopped?.Invoke(name, reason);
        }
        _stopped = stopped.Select(entry => entry.Id).ToHashSet();
    }
}
