using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// People with a rare talent who live in ruins far away. Each one lives in the first ruin of the right kind that the
/// player comes near. Once they have the goods that they want, they move to the town as soon as a bed is free.
/// </summary>
/// <param name="met">Shows the settlers in their ruins. They are villagers without work, separate from those of the town.</param>
/// <param name="listRuinsNear">Returns the ruins around a position.</param>
public class Settlers(
    IReadOnlyList<Settler> settlers,
    Villagers met,
    Town town,
    WalkGrid grid,
    Func<Vector3I, IEnumerable<LandmarkPlan>> listRuinsNear,
    ItemCatalog items,
    Wardrobe wardrobe,
    SeededRandom random)
{
    /// <summary>How far from the middle of the world their ruins are, at least, in blocks.</summary>
    public const int MinDistance = 300;
    /// <summary>How close to a ruin the player must come to meet somebody there, in blocks.</summary>
    private const int MeetingDistance = 120;
    /// <summary>They only leave their ruin when the player is this far away, so that nobody vanishes before their eyes. In blocks.</summary>
    private const float LeavingDistance = 64.0f;
    private const double SecondsBetweenChecks = 2.0;
    private const string DataDir = "res://exploring/settlers/data";

    private readonly HashSet<string> _hired = [];
    private double _secondsToCheck;

    /// <summary>Raised with a text to show the player.</summary>
    public event Action<string>? Said;

    /// <summary>The settlers in their ruins.</summary>
    public Villagers Met => met;

    public static IReadOnlyList<Settler> Load() => DataFolder.Load<Settler>(DataDir);

    public Settler GetSettler(Villager villager) => settlers.First(settler => settler.TraitId == villager.Person.TraitId);

    /// <summary>Whether the settler got their goods and waits for a free bed.</summary>
    public bool IsHired(Villager villager) => _hired.Contains(villager.Person.TraitId);

    public bool CanHire(Villager villager, Inventory inventory) =>
        !IsHired(villager) && GetSettler(villager).Wishes.All(wish => inventory.CountOf(items.Get(wish.ItemId)) >= wish.Count);

    /// <summary>Gives them the goods from the bag. Call it only if CanHire() is true.</summary>
    public void Hire(Villager villager, Inventory inventory)
    {
        foreach (Ingredient wish in GetSettler(villager).Wishes)
        {
            inventory.Remove(items.Get(wish.ItemId), wish.Count);
        }
        _hired.Add(villager.Person.TraitId);
    }

    public void Tick(Vector3 playerPosition, double delta)
    {
        _secondsToCheck -= delta;
        if (_secondsToCheck > 0.0)
            return;
        _secondsToCheck = SecondsBetweenChecks;
        foreach (LandmarkPlan ruin in listRuinsNear(WorldCoords.WorldToBlock(playerPosition)))
        {
            if (((Vector3)ruin.Origin).DistanceTo(playerPosition) <= MeetingDistance && FindResident(ruin) is Settler settler)
            {
                Meet(settler, ruin);
            }
        }
        foreach (Villager villager in met.All.Where(villager => IsHired(villager) && villager.Position.DistanceTo(playerPosition) > LeavingDistance).ToList())
        {
            MoveToTown(villager);
        }
    }

    public SettlersState GetState() => new(met.GetState(), _hired.ToList());

    public void Restore(SettlersState state)
    {
        met.Restore(state.Met);
        _hired.UnionWith(state.Hired);
    }

    /// <summary>Whether the player can meet a new settler in this ruin.</summary>
    public bool MayLiveIn(LandmarkPlan ruin) => FindResident(ruin) != null;

    /// <summary>The settler who waits in this ruin. Null if there is none.</summary>
    private Settler? FindResident(LandmarkPlan ruin) => ruin.Column.Length() < MinDistance
        ? null
        : settlers.FirstOrDefault(settler => settler.Ruin == ruin.Landmark.Name && IsUnknown(settler));

    /// <summary>Whether nobody has met this settler yet. If one dies, the player can find another one elsewhere.</summary>
    private bool IsUnknown(Settler settler) => met.All.Concat(town.Villagers.All).All(villager => villager.Person.TraitId != settler.TraitId);

    private void Meet(Settler settler, LandmarkPlan ruin)
    {
        if (grid.FindCellBeside(ruin.OldChest ?? ruin.Origin) is not Vector3I cell)
            return;
        Dictionary<string, int> stars = settler.MasteredJob == "" ? [] : new Dictionary<string, int> { [settler.MasteredJob] = Skills.MaxStars };
        Person person = new(settler.PersonName, settler.TraitId, wardrobe.Pick(random), stars);
        met.Add(new VillagerState(cell, StrollCenter: cell, Person: person, WalkedDistanceTotal: 0.0));
        Said?.Invoke($"Somebody still lives near here: {ruin.Landmark.Name.ToLower()}");
    }

    /// <summary>Does nothing if no bed is free, or if the land around it isn't loaded.</summary>
    private void MoveToTown(Villager villager)
    {
        if (town.Recruiter.FindFreeBed() is not Vector3I bed || !town.Recruiter.Welcome([villager.Person], bed))
            return;
        _hired.Remove(villager.Person.TraitId);
        met.Remove(villager);
        Said?.Invoke($"{villager.Person.Name} arrived in the town");
    }
}
