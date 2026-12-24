using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Founds a new town around a flag. The pioneers and their supplies come from the largest town.</summary>
public class Founder(Towns towns, IBlockSpace blocks, IReadOnlyList<Supply> supplies, ItemCatalog items)
{
    /// <summary>The smallest distance from the flag to a bed of any town, in blocks.</summary>
    public const int MinDistanceToHomes = 200;
    /// <summary>The largest town must have this many villagers before some of them can leave.</summary>
    public const int MinVillagers = 8;
    public const int PioneerCount = 4;

    private const string BedKey = "bed";
    private const string DataDir = "res://town/founding/data";
    /// <summary>Keeps the land of two towns from overlapping.</summary>
    private const int MinDistanceBetweenFlags = 2 * Town.Radius;

    private static readonly int[] StepsAside = [0, 1, -1, 2, -2];

    private readonly WalkGrid _grid = WalkGrid.Over(blocks);

    public static IReadOnlyList<Supply> LoadSupplies() => DataFolder.Load<Supply>(DataDir);

    /// <summary>Why no town can be founded at this flag now. Null if one can.</summary>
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

    /// <summary>
    /// The villagers who would leave for the new town: the newest ones of the largest town, except
    /// foremen and people who are away.
    /// </summary>
    public IReadOnlyList<Villager> ListPioneers() => FindLargestTown().Villagers.All
        .Where(villager => villager.Worker.Job != Jobs.Foreman && !villager.Worker.IsAway)
        .TakeLast(PioneerCount)
        .ToList();

    /// <summary>What the pioneers would take along. The count is 0 for an item that their town can't spare.</summary>
    public IReadOnlyList<(ItemDefinition Item, int Count)> ListSupplies() => supplies
        .Select(supply => (Item: items.Get(supply.ItemId), supply.Count))
        .Select(wanted => (wanted.Item, Math.Min(wanted.Count, FindLargestTown().CountSpare(wanted.Item))))
        .ToList();

    /// <summary>Founds the town. Check first that ExplainRefusal() returns null.</summary>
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

    /// <summary>A free cell on the ground near the flag, away from where the pioneers appear. Null if there is none.</summary>
    private Vector3I? FindPlaceForChest(Vector3I flag, Vector3I pioneers) =>
        (from x in StepsAside
         from z in StepsAside
         from height in StepsAside
         orderby x * x + z * z
         let cell = flag + new Vector3I(x, height, z)
         where cell != flag && cell != pioneers && blocks.GetBlock(cell) == BlockId.Air && _grid.CanStand(cell)
         select (Vector3I?)cell).FirstOrDefault();

    private Town FindLargestTown() => towns.All.MaxBy(town => town.Villagers.Count)!;

    /// <summary>The distance to the nearest of the positions. Null if there are no positions.</summary>
    private static double? FindDistance(Vector3I from, IEnumerable<Vector3I> positions) =>
        positions.Select(position => (double?)from.DistanceTo(position)).Min();
}
