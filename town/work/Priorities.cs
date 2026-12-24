using System;
using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>
/// What people do first. The player can give an order to a villager, or to a group: a crew, or the people of a job who
/// aren't in a crew. Without one, what the town lacks most comes first.
/// </summary>
public class Priorities(StockGoals goals, ConstructionSites sites, BuildWork building, IReadOnlyList<CrewType> crews, Villagers villagers)
{
    /// <summary>The ids of the duties, by crew or job.</summary>
    private readonly Dictionary<string, IReadOnlyList<string>> _groupOrders = [];

    /// <summary>All that the town can have done. Building comes first.</summary>
    public IReadOnlyList<Duty> ListDuties() => [Duty.Build(sites.All.Count), .. goals.ListDuties(building.CountMissing())];

    /// <summary>What this villager can do now, the first one first.</summary>
    public IReadOnlyList<Duty> ListToDo(Worker worker) => ListFor(worker, ListDuties()).Where(duty => duty.IsToDo).ToList();

    /// <summary>What this villager is there for, the first one first.</summary>
    /// <param name="duties">From ListDuties().</param>
    public IReadOnlyList<Duty> ListFor(Worker worker, IReadOnlyList<Duty> duties)
    {
        Func<Duty, bool> isTheirs = ChoosesJob(worker) ? duty => IsForGroup(duty, worker.CrewId!) : duty => IsForGroup(duty, worker.Job);
        return Sort(duties.Where(isTheirs), FindOrder(worker));
    }

    /// <param name="group">The id of a crew, or a job.</param>
    /// <param name="duties">From ListDuties().</param>
    public IReadOnlyList<Duty> ListFor(string group, IReadOnlyList<Duty> duties) =>
        Sort(duties.Where(duty => IsForGroup(duty, group)), _groupOrders.GetValueOrDefault(group));

    public IReadOnlyList<Villager> ListMembers(string group) => villagers.All.Where(villager => GetGroup(villager.Worker) == group).ToList();

    public bool HasOrder(string group) => _groupOrders.ContainsKey(group);

    /// <param name="order">The ids of the duties. Null to do what the town lacks most.</param>
    public void SetOrder(string group, IReadOnlyList<string>? order)
    {
        if (order == null)
        {
            _groupOrders.Remove(group);
        }
        else
        {
            _groupOrders[group] = order;
        }
        foreach (Villager member in ListMembers(group))
        {
            FollowOrder(member.Worker);
        }
    }

    /// <param name="order">The ids of the duties. Null to do as the group does.</param>
    public void SetOrder(Worker worker, IReadOnlyList<string>? order)
    {
        worker.OwnOrder = order;
        FollowOrder(worker);
    }

    /// <summary>In a crew with a foreman and an order, people take any job of the crew to follow it.</summary>
    public bool ChoosesJob(Worker worker) =>
        worker.CrewId != null && worker.Job != Jobs.Foreman && FindOrder(worker) != null
        && villagers.All.Any(other => other.Worker.CrewId == worker.CrewId && other.Worker.Job == Jobs.Foreman);

    public PrioritiesState GetState() => new(_groupOrders.ToDictionary());

    public void Restore(PrioritiesState state)
    {
        foreach ((string group, IReadOnlyList<string> order) in state.GroupOrders)
        {
            _groupOrders[group] = order;
        }
    }

    private static string GetGroup(Worker worker) => worker.CrewId ?? worker.Job;

    private IReadOnlyList<string>? FindOrder(Worker worker) => worker.OwnOrder ?? _groupOrders.GetValueOrDefault(GetGroup(worker));

    private bool IsForGroup(Duty duty, string group) =>
        group == Jobs.Any || duty.Job == group || (crews.FirstOrDefault(crew => crew.Id == group)?.Jobs.Contains(duty.Job) ?? false);

    /// <summary>Somebody who does what now comes later drops it at once: the player waits for the change.</summary>
    private void FollowOrder(Worker worker)
    {
        Duty? first = ListToDo(worker).FirstOrDefault(duty => !worker.Obstacles.ContainsKey(duty.Id));
        if (first != null && first.Id != worker.DutyId)
        {
            worker.DropDuty();
        }
    }

    /// <summary>What isn't in the order, such as a new good, comes after it.</summary>
    private static List<Duty> Sort(IEnumerable<Duty> duties, IReadOnlyList<string>? order)
    {
        Dictionary<string, int> ranks = (order ?? []).Index().ToDictionary(entry => entry.Item, entry => entry.Index);
        return duties.OrderBy(duty => ranks.GetValueOrDefault(duty.Id, int.MaxValue)).ThenByDescending(duty => duty.Shortage).ToList();
    }
}
