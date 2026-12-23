using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Starts a new town around a flag, with people from the largest one.</summary>
public class Founder(Towns towns, WalkGrid grid)
{
    /// <summary>In blocks.</summary>
    public const int MinDistanceToHomes = 200;
    /// <summary>In the town they leave, before they go.</summary>
    public const int MinVillagers = 8;
    public const int PioneerCount = 4;

    private const string BedKey = "bed";
    /// <summary>So that no place belongs to two towns.</summary>
    private const int MinDistanceBetweenFlags = 2 * Town.Radius;

    /// <summary>Null if the town can be founded now.</summary>
    public string? ExplainRefusal(Vector3I flag)
    {
        if (FindDistance(flag, towns.Fixtures.Find(BedKey)) is double toHome && toHome < MinDistanceToHomes)
            return $"Too close to other homes: they are {toHome:0} blocks away, and a new town needs {MinDistanceToHomes}";
        if (FindDistance(flag, towns.All.Select(town => town.Flag).OfType<Vector3I>()) is double toFlag && toFlag < MinDistanceBetweenFlags)
            return $"Too close to another town's flag: it is {toFlag:0} blocks away, and a new town needs {MinDistanceBetweenFlags}";
        if (FindLargestTown().Villagers.Count < MinVillagers)
            return $"A town needs {MinVillagers} villagers before some of them leave to found another one";
        return grid.FindCellBeside(flag) == null ? "There is no room to stand beside the flag" : null;
    }

    /// <summary>The ones who would go: those who came last, but no foreman.</summary>
    public IReadOnlyList<Villager> ListPioneers() => FindLargestTown().Villagers.All
        .Where(villager => villager.Worker.Job != Jobs.Foreman)
        .TakeLast(PioneerCount)
        .ToList();

    /// <summary>Check ExplainRefusal() first.</summary>
    public Town Found(Vector3I flag)
    {
        Villagers previous = FindLargestTown().Villagers;
        IReadOnlyList<Villager> pioneers = ListPioneers();
        Vector3I cell = grid.FindCellBeside(flag)!.Value;
        Town town = towns.Add(flag);
        foreach (Villager pioneer in pioneers)
        {
            VillagerState state = previous.Remove(pioneer);
            town.Villagers.Add(state with { Cell = cell, StrollCenter = cell, Destination = null, Bed = null, Worker = state.Worker! with { CrewId = null } });
        }
        town.Start(null);
        return town;
    }

    private Town FindLargestTown() => towns.All.MaxBy(town => town.Villagers.Count)!;

    /// <summary>To the nearest one. Null if there's none.</summary>
    private static double? FindDistance(Vector3I from, IEnumerable<Vector3I> positions) =>
        positions.Select(position => (double?)from.DistanceTo(position)).Min();
}
