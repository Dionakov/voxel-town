using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Lets new people move in, and gives everybody a bed in a valid home.</summary>
public class Recruiter(Traits traits, BuildingInspector buildings, Villagers villagers, WalkGrid grid)
{
    public const string BedKey = "bed";
    private const double SecondsBetweenChecks = 2.0;

    private double _secondsToCheck;

    /// <summary>The bed that the player keeps for themselves. Null if they have none.</summary>
    public Vector3I? PlayerBed { get; set; }

    /// <summary>Null if there is no free bed in a valid home.</summary>
    public Vector3I? FindFreeBed() => ListFreeBeds().Cast<Vector3I?>().FirstOrDefault();

    /// <summary>The beds in valid homes that belong to nobody.</summary>
    public IEnumerable<Vector3I> ListFreeBeds() =>
        buildings.ListValid(BedKey).Except(villagers.All.Select(villager => villager.Bed).Append(PlayerBed).OfType<Vector3I>());

    public Villager? FindOwner(Vector3I bed) => villagers.All.FirstOrDefault(villager => villager.Bed == bed);

    /// <summary>
    /// Gives a bed to the player, instead of the one they had. If a villager sleeps there, they move to a free bed.
    /// Returns false, and changes nothing, if there is no free bed for them.
    /// </summary>
    public bool KeepForPlayer(Vector3I bed)
    {
        if (FindOwner(bed) is Villager owner)
        {
            if (FindFreeBed() is not Vector3I newBed)
                return false;
            owner.Bed = newBed;
        }
        PlayerBed = bed;
        return true;
    }

    /// <summary>Gives a bed to a villager. Whoever slept there gets the villager's old bed instead, or stays without one.</summary>
    public void Give(Vector3I bed, Villager villager)
    {
        if (PlayerBed == bed)
        {
            PlayerBed = villager.Bed;
        }
        else if (FindOwner(bed) is Villager owner)
        {
            owner.Bed = villager.Bed;
        }
        villager.Bed = bed;
    }

    /// <summary>Gives free beds to the villagers who have none, for example because their bed was removed.</summary>
    public void Tick(double delta)
    {
        _secondsToCheck -= delta;
        if (_secondsToCheck > 0.0)
            return;
        _secondsToCheck = SecondsBetweenChecks;
        if (PlayerBed is Vector3I playerBed && !buildings.IsThere(playerBed, BedKey))
        {
            PlayerBed = null;
        }
        foreach (Villager villager in villagers.All.Where(villager => villager.Bed is not Vector3I bed || !buildings.IsThere(bed, BedKey)))
        {
            villager.Bed = FindFreeBed();
        }
    }

    /// <summary>
    /// Gives new beds to the people who live in a building that is about to be taken down, the player included. If no
    /// bed is free, they keep their old one.
    /// </summary>
    public void Rehouse(ConstructionSite leaving)
    {
        if (PlayerBed is Vector3I playerBed && leaving.Find(playerBed) != null)
        {
            PlayerBed = FindFreeBed() ?? PlayerBed;
        }
        foreach (Villager villager in villagers.All.Where(villager => villager.Bed is Vector3I bed && leaving.Find(bed) != null))
        {
            villager.Bed = FindFreeBed() ?? villager.Bed;
        }
    }

    public Trait GetTrait(Person person) => traits.Find(person.TraitId) ?? traits.Ordinary;

    /// <summary>
    /// Lets a whole group move in. Returns false, and changes nothing, if there aren't
    /// enough free beds for all of them.
    /// </summary>
    /// <param name="tradeCounter">The newcomers appear beside this block.</param>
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
        villagers.Add(new VillagerState(cell, StrollCenter: cell, Person: person, Bed: bed, WalkedDistanceTotal: 0.0));
}
