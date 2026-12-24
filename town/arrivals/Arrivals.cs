using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Groups who ask to live in the town, for free. They come when homes and food wait for them, and the player answers.</summary>
public class Arrivals(Recruiter recruiter, BuildingInspector buildings, Chests chests, Villagers villagers, PeopleMaker peopleMaker)
{
    public const double SecondsBetweenGroups = 10.0 * 60.0;
    /// <summary>Nobody hears of a smaller town.</summary>
    public const int MinVillagers = 8;
    public const int MinGroupSize = 2;
    /// <summary>The largest group for a small town. It grows with the town, up to MaxGroupSize.</summary>
    public const int SmallGroupSize = 4;
    public const int MaxGroupSize = 12;
    /// <summary>One more person may come for this many who live there.</summary>
    public const int VillagersPerNewcomer = 5;
    /// <summary>In the chests, for everybody who lives there and the group.</summary>
    public const int MealsPerPerson = 3;
    private const double SecondsBetweenChecks = 10.0;
    private const string TradeCounterKey = "trade_counter";
    /// <summary>In this order, again and again in a large group.</summary>
    private static readonly TraitKind[] GroupKinds = [TraitKind.Ordinary, TraitKind.Drawback, TraitKind.Ordinary, TraitKind.Talent];

    public event Action? GroupCame;

    /// <summary>Who waits for an answer. Empty most of the time.</summary>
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

    /// <summary>Returns false, and lets them wait, when there aren't enough beds any more.</summary>
    /// <param name="tradeCounter">Where they arrive.</param>
    public bool Welcome(Vector3I tradeCounter)
    {
        if (!recruiter.Welcome(Group, tradeCounter))
            return false;
        SendAway();
        return true;
    }

    /// <summary>Another group comes later.</summary>
    public void SendAway()
    {
        Group = [];
        _secondsToNext = SecondsBetweenGroups;
    }

    /// <summary>As many as the free beds, the food and the size of the town allow. 0 when the town can't have any.</summary>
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
