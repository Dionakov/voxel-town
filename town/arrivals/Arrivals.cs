using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Sends people who ask to live in the town, for free: one at a time to a small town, and whole groups to a larger one.
/// They only come when there are enough free beds and food for them. The player accepts or refuses.
/// </summary>
public class Arrivals(
    Recruiter recruiter,
    BuildingInspector buildings,
    Chests chests,
    Villagers villagers,
    PeopleMaker peopleMaker,
    SeededRandom random)
{
    /// <summary>The time between two arrivals in a town that is too small for groups.</summary>
    public const double SecondsBetweenPeople = 3.0 * 60.0;
    public const double SecondsBetweenGroups = 10.0 * 60.0;
    /// <summary>Somebody comes at the earliest this long after the town has all it needs for them.</summary>
    public const double SecondsToPrepare = 60.0;
    /// <summary>People come one at a time to a town with fewer villagers.</summary>
    public const int MinVillagersForGroups = 8;
    /// <summary>The largest group that can come to a small town. This limit grows with the town, up to MaxGroupSize.</summary>
    private const int SmallGroupSize = 4;
    private const int MaxGroupSize = 12;
    /// <summary>The largest group grows by one person for each time the town has this many villagers.</summary>
    private const int VillagersPerNewcomer = 5;
    /// <summary>People only come if the chests hold this many meals for each villager and each newcomer.</summary>
    private const int MealsPerPerson = 3;
    private const double SecondsBetweenChecks = 1.0;
    public const string TradeCounterKey = "trade_counter";
    /// <summary>
    /// The kinds of people who come, in order. Each group starts at a random place in this list, and goes back to the
    /// beginning after the end.
    /// </summary>
    private static readonly TraitKind[] Kinds = [TraitKind.Ordinary, TraitKind.Drawback, TraitKind.Ordinary, TraitKind.Talent];

    public event Action? GroupCame;

    /// <summary>The people who wait for the player's answer, often only one. Empty when nobody is waiting.</summary>
    public IReadOnlyList<Person> Group { get; private set; } = [];

    private double _secondsToNext = SecondsToPrepare;
    private double _secondsSinceCheck;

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
        _secondsSinceCheck += delta;
        if (_secondsSinceCheck < SecondsBetweenChecks)
            return;
        _secondsToNext -= _secondsSinceCheck;
        _secondsSinceCheck = 0.0;
        if (ExplainObstacle() != null)
        {
            _secondsToNext = Math.Max(_secondsToNext, SecondsToPrepare);
        }
        else if (_secondsToNext <= 0.0)
        {
            Group = MakeGroup(GetNextGroupSize());
            GroupCame?.Invoke();
        }
    }

    /// <summary>Says who waits for an answer, when somebody comes, or why nobody does.</summary>
    public string Describe()
    {
        if (Group.Count > 0)
            return Group.Count == 1 ? $"{Group[0].Name} wants to live here. Answer at the trade counter." : $"{Group.Count} people want to live here. Answer them at the trade counter.";
        if (ExplainObstacle() is string obstacle)
            return $"Nobody comes: {obstacle}";
        int minutes = Math.Max((int)Math.Ceiling(_secondsToNext / 60.0), 1);
        return $"Somebody comes in about {minutes} min";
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
        _secondsToNext = villagers.Count < MinVillagersForGroups ? SecondsBetweenPeople : SecondsBetweenGroups;
    }

    /// <summary>What the town is missing for one more person. Null if it is ready.</summary>
    private string? ExplainObstacle()
    {
        if (!buildings.ListValid(TradeCounterKey).Any())
            return "the town has no Trade Spot";
        if (recruiter.FindFreeBed() == null)
            return "no free bed in a home";
        int meals = CountMeals();
        int needed = (villagers.Count + 1) * MealsPerPerson;
        return meals < needed ? $"the chests hold {meals} meals, and it takes {needed}" : null;
    }

    /// <summary>The size of the next group, limited by the free beds, the food and the size of the town.</summary>
    private int GetNextGroupSize()
    {
        int largest = villagers.Count < MinVillagersForGroups ? 1 : Math.Clamp(villagers.Count / VillagersPerNewcomer, SmallGroupSize, MaxGroupSize);
        int fed = CountMeals() / MealsPerPerson - villagers.Count;
        return Math.Min(Math.Min(recruiter.ListFreeBeds().Count(), fed), largest);
    }

    private int CountMeals() => chests.All.Values.Sum(chest => chest.Counts.Where(content => content.Key.Food > 0.0).Sum(content => content.Value));

    private List<Person> MakeGroup(int size)
    {
        List<Person> group = [];
        List<string> takenNames = villagers.All.Select(villager => villager.Person.Name).ToList();
        int firstKind = random.NextInt(0, Kinds.Length - 1);
        for (int index = 0; index < size; index++)
        {
            group.Add(peopleMaker.Make(Kinds[(firstKind + index) % Kinds.Length], takenNames.Concat(group.Select(person => person.Name))));
        }
        return group;
    }
}
