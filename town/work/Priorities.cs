using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Decides in which order villagers do their duties. By default, they start with what the town lacks
/// most. The player can choose another order for one villager or for a group. A group is a crew, or
/// everyone who has only that job and no crew.
/// </summary>
public class Priorities(StockGoals goals, ConstructionSites sites, BuildWork building, IReadOnlyList<CrewType> crews, Villagers villagers)
{
    /// <summary>The orders that the player chose for groups: lists of duty ids, by crew id or job name.</summary>
    private readonly Dictionary<string, IReadOnlyList<string>> _groupOrders = [];

    /// <summary>Everything that the town may need done. Building is first in the list.</summary>
    public IReadOnlyList<Duty> ListDuties() => [Duty.Build(sites.All.Count), .. goals.ListDuties(building.CountMissing())];

    /// <summary>The duties that this villager can do and that aren't finished, in the order in which to do them.</summary>
    public IReadOnlyList<Duty> ListToDo(Worker worker) => ListFor(worker, ListDuties()).Where(duty => duty.IsToDo).ToList();

    /// <summary>All the duties of this villager, finished or not, in the order in which to do them.</summary>
    /// <param name="duties">The result of ListDuties().</param>
    public IReadOnlyList<Duty> ListFor(Worker worker, IReadOnlyList<Duty> duties)
    {
        IReadOnlyList<string> groups = ListGroups(worker);
        return Sort(duties.Where(duty => groups.Any(group => IsForGroup(duty.Job, group))), FindOrder(worker));
    }

    /// <param name="group">A crew id or a job name.</param>
    /// <param name="duties">The result of ListDuties().</param>
    public IReadOnlyList<Duty> ListFor(string group, IReadOnlyList<Duty> duties) =>
        Sort(duties.Where(duty => IsForGroup(duty.Job, group)), _groupOrders.GetValueOrDefault(group));

    public IReadOnlyList<Villager> ListMembers(string group) => villagers.All.Where(villager => GetGroup(villager.Worker) == group).ToList();

    /// <summary>Whether a villager has this job, or can take it because of their crew.</summary>
    public bool DoesAnybody(string job) => villagers.All.Any(villager => ListGroups(villager.Worker).Any(group => IsForGroup(job, group)));

    public bool HasOrder(string group) => _groupOrders.ContainsKey(group);

    /// <param name="order">Duty ids. Null to start with what the town lacks most.</param>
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

    /// <param name="order">Duty ids. Null to follow the order of their group.</param>
    public void SetOrder(Worker worker, IReadOnlyList<string>? order)
    {
        worker.OwnOrder = order;
        FollowOrder(worker);
    }

    /// <summary>
    /// Whether a villager should rather do something else, because the work is far from their bed and somebody who lives
    /// there can do it. Never for building, nor for a villager without a home, or with an order of their own.
    /// </summary>
    public bool IsLeftToNeighbors(Worker worker, Duty duty, Vector3I place) =>
        duty.Task != null && worker.Bed != null && worker.OwnOrder == null && !worker.LivesNear(place)
        && villagers.All.Any(other => other.Worker.LivesNear(place) && ListGroups(other.Worker).Any(group => IsForGroup(duty.Job, group)));

    /// <summary>
    /// Whether this villager switches between the jobs of their crew by themselves. They do if the crew has a foreman
    /// and there is an order to follow.
    /// </summary>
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

    /// <summary>The crew or the jobs whose duties the villager can do.</summary>
    private IReadOnlyList<string> ListGroups(Worker worker) => ChoosesJob(worker) ? [worker.CrewId!] : worker.Jobs;

    /// <summary>The group whose order the villager follows. Null for somebody with several jobs, who isn't in a group.</summary>
    private static string? GetGroup(Worker worker) => worker.CrewId ?? (worker.Jobs.Count == 1 ? worker.Job : null);

    private IReadOnlyList<string>? FindOrder(Worker worker) =>
        worker.OwnOrder ?? (GetGroup(worker) is string group ? _groupOrders.GetValueOrDefault(group) : null);

    private bool IsForGroup(string job, string group) =>
        group == Jobs.Any || job == group || (crews.FirstOrDefault(crew => crew.Id == group)?.Jobs.Contains(job) ?? false);

    /// <summary>
    /// Applies a new order at once: a villager who is working on something that now comes later drops it, so
    /// that the player sees the effect.
    /// </summary>
    private void FollowOrder(Worker worker)
    {
        Duty? first = ListToDo(worker).FirstOrDefault(duty => !worker.Obstacles.ContainsKey(duty.Id));
        if (first != null && first.Id != worker.DutyId)
        {
            worker.DropDuty();
        }
    }

    /// <summary>Sorts the duties by the order. Duties that aren't in the order, such as new goods, come last.</summary>
    private static List<Duty> Sort(IEnumerable<Duty> duties, IReadOnlyList<string>? order)
    {
        Dictionary<string, int> ranks = (order ?? []).Index().ToDictionary(entry => entry.Item, entry => entry.Index);
        return duties.OrderBy(duty => ranks.GetValueOrDefault(duty.Id, int.MaxValue)).ThenByDescending(duty => duty.Shortage).ToList();
    }
}
