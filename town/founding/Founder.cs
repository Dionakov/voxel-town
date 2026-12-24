using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Starts a new town around a flag, with people from the largest one and what that town can spare.</summary>
public class Founder(Towns towns, IBlockSpace blocks, IReadOnlyList<Supply> supplies, ItemCatalog items)
{
    /// <summary>In blocks.</summary>
    public const int MinDistanceToHomes = 200;
    /// <summary>In the town they leave, before they go.</summary>
    public const int MinVillagers = 8;
    public const int PioneerCount = 4;

    private const string BedKey = "bed";
    private const string DataDir = "res://town/founding/data";
    /// <summary>So that no place belongs to two towns.</summary>
    private const int MinDistanceBetweenFlags = 2 * Town.Radius;

    private static readonly int[] StepsAside = [0, 1, -1, 2, -2];

    private readonly WalkGrid _grid = WalkGrid.Over(blocks);

    public static IReadOnlyList<Supply> LoadSupplies() => DataFolder.Load<Supply>(DataDir);

    /// <summary>Null if the town can be founded now.</summary>
    public string? ExplainRefusal(Vector3I flag)
    {
        if (FindDistance(flag, towns.Fixtures.Find(BedKey)) is double toHome && toHome < MinDistanceToHomes)
            return $"Too close to other homes: they are {toHome:0} blocks away, and a new town needs {MinDistanceToHomes}";
        if (FindDistance(flag, towns.All.Select(town => town.Flag).OfType<Vector3I>()) is double toFlag && toFlag < MinDistanceBetweenFlags)
            return $"Too close to another town's flag: it is {toFlag:0} blocks away, and a new town needs {MinDistanceBetweenFlags}";
        if (FindLargestTown().Villagers.Count < MinVillagers)
            return $"A town needs {MinVillagers} villagers before some of them leave to found another one";
        return _grid.FindCellBeside(flag) == null ? "There is no room to stand beside the flag" : null;
    }

    /// <summary>The ones who would go: those who came last, but no foreman and nobody who is away.</summary>
    public IReadOnlyList<Villager> ListPioneers() => FindLargestTown().Villagers.All
        .Where(villager => villager.Worker.Job != Jobs.Foreman && !villager.Worker.IsAway)
        .TakeLast(PioneerCount)
        .ToList();

    /// <summary>What they would take along, with 0 for what their town can't spare.</summary>
    public IReadOnlyList<(ItemDefinition Item, int Count)> ListSupplies() => supplies
        .Select(supply => (Item: items.Get(supply.ItemId), supply.Count))
        .Select(wanted => (wanted.Item, Math.Min(wanted.Count, Shipments.CountSpare(FindLargestTown(), wanted.Item))))
        .ToList();

    /// <summary>Check ExplainRefusal() first.</summary>
    public Town Found(Vector3I flag)
    {
        Town home = FindLargestTown();
        IReadOnlyList<Villager> pioneers = ListPioneers();
        IReadOnlyList<(ItemDefinition Item, int Count)> taken = ListSupplies();
        Vector3I cell = _grid.FindCellBeside(flag)!.Value;
        Town town = towns.Add(flag);
        foreach (Villager pioneer in pioneers)
        {
            town.TakeIn(home.Villagers.Remove(pioneer), cell, bed: null);
        }
        town.Start(null);
        if (FindPlaceForChest(flag, cell) is Vector3I place && blocks.SetBlock(place, BlockRegistry.GetByKey(Chests.BlockKey).Id))
        {
            foreach ((ItemDefinition item, int count) in taken)
            {
                town.Chests.Add(item, home.Chests.Take(item, count));
            }
        }
        return town;
    }

    /// <summary>On the ground beside the flag, but not where the pioneers stand. Null if there's no room.</summary>
    private Vector3I? FindPlaceForChest(Vector3I flag, Vector3I pioneers) =>
        (from x in StepsAside
         from z in StepsAside
         from height in StepsAside
         orderby x * x + z * z
         let cell = flag + new Vector3I(x, height, z)
         where cell != flag && cell != pioneers && blocks.GetBlock(cell) == BlockId.Air && _grid.CanStand(cell)
         select (Vector3I?)cell).FirstOrDefault();

    private Town FindLargestTown() => towns.All.MaxBy(town => town.Villagers.Count)!;

    /// <summary>To the nearest one. Null if there's none.</summary>
    private static double? FindDistance(Vector3I from, IEnumerable<Vector3I> positions) =>
        positions.Select(position => (double?)from.DistanceTo(position)).Min();
}
