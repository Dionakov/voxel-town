using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Finds out how happy the villagers are with where they live.</summary>
public class HomeLife(Villagers villagers, BuildingInspector buildings, Fixtures fixtures)
{
    private readonly StringName[] _stations = StockGoals.LoadTasks().OfType<CraftTask>().Select(task => task.Station).Distinct().ToArray();
    private int _lastAsked;

    /// <summary>Updates one villager in each tick, in turn. Checking all the homes at once would be slow after a change.</summary>
    public void Tick()
    {
        if (villagers.Count == 0)
            return;
        _lastAsked = (_lastAsked + 1) % villagers.Count;
        Villager villager = villagers.All[_lastAsked];
        // They stay as they were while their home is too far away to be checked.
        villager.Worker.Happiness = villager.Bed is Vector3I bed ? Inspect(bed) ?? villager.Worker.Happiness : Happiness.WithoutHome;
    }

    /// <summary>How happy a villager who sleeps in that bed is. Null if the home isn't loaded.</summary>
    public Happiness? Inspect(Vector3I bed)
    {
        BuildingReport? report = buildings.Inspect(bed, Recruiter.BedKey);
        if (report == null)
            return Happiness.WithoutHome;
        return report is { IsValid: true, Home: null } ? null : Happiness.Rate(report.Home, LookAround(bed, report.Home?.Beds ?? new HashSet<Vector3I> { bed }));
    }

    /// <param name="ownBeds">The beds whose owners aren't neighbors, because they live in the same home.</param>
    public Surroundings LookAround(Vector3I position, IReadOnlySet<Vector3I> ownBeds)
    {
        return new Surroundings(
            villagers.All.Select(villager => villager.Bed).OfType<Vector3I>().Count(bed => IsNear(bed) && !ownBeds.Contains(bed)),
            _stations.Sum(station => fixtures.Find(station).Count(IsNear)));

        bool IsNear(Vector3I other) => position.DistanceTo(other) <= Surroundings.Distance;
    }
}
