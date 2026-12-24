using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Brings the people who are hired into the town. Each needs a free bed in a valid home.</summary>
public class Recruiter(Trade trade, Traits traits, BuildingInspector buildings, Villagers villagers, WalkGrid grid)
{
    private const string BedKey = "bed";
    private const double SecondsBetweenChecks = 2.0;

    private double _secondsToCheck;

    /// <summary>Null when every bed of a valid home is taken.</summary>
    public Vector3I? FindFreeBed() => ListFreeBeds().Cast<Vector3I?>().FirstOrDefault();

    /// <summary>The ones of valid homes.</summary>
    public IEnumerable<Vector3I> ListFreeBeds() =>
        buildings.ListValid(BedKey).Except(villagers.All.Select(villager => villager.Bed).OfType<Vector3I>());

    /// <summary>Gives free beds to those who have none: pioneers, and people whose bed was taken away.</summary>
    public void Tick(double delta)
    {
        _secondsToCheck -= delta;
        if (_secondsToCheck > 0.0)
            return;
        _secondsToCheck = SecondsBetweenChecks;
        foreach (Villager villager in villagers.All.Where(villager => villager.Bed is not Vector3I bed || !buildings.IsThere(bed, BedKey)))
        {
            villager.Bed = FindFreeBed();
        }
    }

    /// <summary>Those who live there move to free beds, before somebody else takes them. Without one, they stay.</summary>
    public void Rehouse(ConstructionSite leaving)
    {
        foreach (Villager villager in villagers.All.Where(villager => villager.Bed is Vector3I bed && leaving.Find(bed) != null))
        {
            villager.Bed = FindFreeBed() ?? villager.Bed;
        }
    }

    /// <summary>Null if the person can be hired now.</summary>
    public string? ExplainRefusal(Person person)
    {
        if (!trade.CanPay(GetTrait(person)))
            return "Not enough Toxels";
        return FindFreeBed() == null ? "Needs a free bed" : null;
    }

    public Trait GetTrait(Person person) => traits.Find(person.TraitId) ?? traits.Ordinary;

    /// <summary>Returns false, and changes nothing, when it isn't possible.</summary>
    /// <param name="index">In the people for hire.</param>
    /// <param name="tradeCounter">Where they arrive.</param>
    public bool Hire(int index, Vector3I tradeCounter)
    {
        Person person = trade.ForHire[index];
        if (!trade.CanPay(GetTrait(person)) || FindFreeBed() is not Vector3I bed || grid.FindCellBeside(tradeCounter) is not Vector3I cell)
            return false;
        trade.Hire(index, GetTrait(person), villagers.All.Select(villager => villager.Person.Name));
        Settle(person, cell, bed);
        return true;
    }

    /// <summary>All of them or nobody, for free. Returns false, and changes nothing, when there aren't enough beds.</summary>
    /// <param name="tradeCounter">Where they arrive.</param>
    public bool Welcome(IReadOnlyCollection<Person> people, Vector3I tradeCounter)
    {
        List<Vector3I> beds = ListFreeBeds().Take(people.Count).ToList();
        if (beds.Count < people.Count || grid.FindCellBeside(tradeCounter) is not Vector3I cell)
            return false;
        foreach ((Person person, Vector3I bed) in people.Zip(beds))
        {
            Settle(person, cell, bed);
        }
        return true;
    }

    private void Settle(Person person, Vector3I cell, Vector3I bed) =>
        villagers.Add(new VillagerState(cell, StrollCenter: cell, Person: person, Bed: bed));
}
