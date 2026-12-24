using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Sends groups of people who ask to live in the town, for free. A group only comes when there are enough free
/// beds and food for it. The player accepts or refuses.
/// </summary>
public class Arrivals(Recruiter recruiter, BuildingInspector buildings, Chests chests, Villagers villagers, PeopleMaker peopleMaker)
{
    public const double SecondsBetweenGroups = 10.0 * 60.0;
    /// <summary>No group comes to a town with fewer villagers.</summary>
    public const int MinVillagers = 8;
    private const int MinGroupSize = 2;
    /// <summary>The largest group that can come to a small town. This limit grows with the town, up to MaxGroupSize.</summary>
    private const int SmallGroupSize = 4;
    private const int MaxGroupSize = 12;
    /// <summary>The largest group grows by one person for each time the town has this many villagers.</summary>
    private const int VillagersPerNewcomer = 5;
    /// <summary>A group only comes if the chests hold this many meals for each villager and each newcomer.</summary>
    private const int MealsPerPerson = 3;
    private const double SecondsBetweenChecks = 10.0;
    private const string TradeCounterKey = "trade_counter";
    /// <summary>The kinds of people in a group, in order. A group larger than this list starts over from the beginning.</summary>
    private static readonly TraitKind[] GroupKinds = [TraitKind.Ordinary, TraitKind.Drawback, TraitKind.Ordinary, TraitKind.Talent];

    public event Action? GroupCame;

    /// <summary>The group that waits for the player's answer. Empty when nobody is waiting.</summary>
    public IReadOnlyList<Person> Group { get; private set; } = [];

    private double _secondsToNext = SecondsBetweenGroups;

    public ArrivalsState GetState() => new(_secondsToNext, Group);

    public void Restore(ArrivalsState state)
    {
        _secondsToNext = state.SecondsToNext;
        Group = state.Group;
    }

    public void Tick(double delta)
    {
        if (Group.Count > 0)
            return;
        _secondsToNext -= delta;
        if (_secondsToNext > 0.0)
            return;
        int size = GetNextGroupSize();
        if (size < MinGroupSize)
        {
            _secondsToNext = SecondsBetweenChecks;
            return;
        }
        Group = MakeGroup(size);
        GroupCame?.Invoke();
    }

    /// <summary>
    /// Accepts the group. If there aren't enough free beds any more, returns false and the group keeps waiting.
    /// </summary>
    /// <param name="tradeCounter">The newcomers appear beside this block.</param>
    public bool Welcome(Vector3I tradeCounter)
    {
        if (!recruiter.Welcome(Group, tradeCounter))
            return false;
        SendAway();
        return true;
    }

    /// <summary>Empties the group and restarts the timer for the next one.</summary>
    public void SendAway()
    {
        Group = [];
        _secondsToNext = SecondsBetweenGroups;
    }

    /// <summary>
    /// The size of the next group, limited by the free beds, the food and the size of the town. 0 if
    /// the town isn't ready for a group.
    /// </summary>
    private int GetNextGroupSize()
    {
        if (villagers.Count < MinVillagers || !buildings.ListValid(TradeCounterKey).Any())
            return 0;
        int meals = chests.All.Values.Sum(chest => chest.Counts.Where(content => content.Key.Food > 0.0).Sum(content => content.Value));
        int fed = meals / MealsPerPerson - villagers.Count;
        int largest = Math.Clamp(villagers.Count / VillagersPerNewcomer, SmallGroupSize, MaxGroupSize);
        return Math.Min(Math.Min(recruiter.ListFreeBeds().Count(), fed), largest);
    }

    private List<Person> MakeGroup(int size)
    {
        List<Person> group = [];
        List<string> takenNames = villagers.All.Select(villager => villager.Person.Name).ToList();
        for (int index = 0; index < size; index++)
        {
            group.Add(peopleMaker.Make(GroupKinds[index % GroupKinds.Length], takenNames.Concat(group.Select(person => person.Name))));
        }
        return group;
    }
}
