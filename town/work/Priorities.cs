using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>What people do first.</summary>
public class Priorities(StockGoals goals, ConstructionSites sites, BuildWork building)
{
    /// <summary>All that the town can have done. Building comes first.</summary>
    public IReadOnlyList<Duty> ListDuties() => [Duty.Build(sites.All.Count), .. goals.ListDuties(building.CountMissing())];

    /// <summary>What this villager can do now, the most urgent first.</summary>
    public IReadOnlyList<Duty> ListToDo(Worker worker) =>
        Sort(ListDuties().Where(duty => worker.Job == Jobs.Any || duty.Job == worker.Job)).Where(duty => duty.IsToDo).ToList();

    /// <summary>What the town lacks most comes first.</summary>
    private static IEnumerable<Duty> Sort(IEnumerable<Duty> duties) => duties.OrderByDescending(duty => duty.Shortage);
}
