using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Plants seeds in the fields of their crop. Villagers never plant anything outside a field.</summary>
public static class Planting
{
    /// <summary>How far the villager goes from one plant to the next, in blocks.</summary>
    private const int NextCellDistance = 8;
    /// <summary>The smallest distance between two trees of a field, in blocks.</summary>
    private const int TreeSpacing = 5;
    private const int HeightOfATree = 8;
    private const double SecondsPerPlant = 1.0;

    /// <summary>Null if no field has room for these seeds, or if there are no seeds in the chests.</summary>
    public static Errand? FindErrand(Worker worker, TownWork work, Vector3I chest, StringName seedsId)
    {
        ItemDefinition seeds = work.Items.Get(seedsId);
        return FindSoil(worker, work, chest, seeds) is Vector3I soil && work.FindChest(worker, content => content.CountOf(seeds) > 0) is Vector3I store
            ? new Errand($"Planting {seeds.DisplayName.ToLower()}", soil, Plant(worker, work, seeds, store, soil))
            : null;
    }

    private static Vector3I? FindSoil(Worker worker, TownWork work, Vector3I center, ItemDefinition seeds, int maxDistance = TownWork.WorkDistance) =>
        work.FindNearest(worker, center, type => type.Crop == seeds.Id, soil => HasRoom(work, seeds.Block!, soil + Vector3I.Up), maxDistance);

    private static bool HasRoom(TownWork work, BlockType plant, Vector3I cell)
    {
        if (!Farmland.HasRoomForPlant(work.Blocks, cell))
            return false;
        if (plant.GrowsIntoTree == null)
            return true;
        BlockBox tree = new(cell + new Vector3I(-1, 0, -1), cell + new Vector3I(1, HeightOfATree - 1, 1));
        Vector3I spacing = new(TreeSpacing - 1, 1, TreeSpacing - 1);
        return tree.Cells.All(other => Farmland.HasRoomForPlant(work.Blocks, other))
            && !new BlockBox(cell - spacing, cell + spacing).Cells.Any(other => IsTree(BlockRegistry.GetType(work.Blocks.GetBlock(other))));

        static bool IsTree(BlockType type) => type.IsTrunk || type.GrowsIntoTree != null;
    }

    private static IEnumerable<Step> Plant(Worker worker, TownWork work, ItemDefinition seeds, Vector3I store, Vector3I firstSoil)
    {
        yield return new GoStep(store, work.ListCellsAround(store, worker.Walker.Cell));
        if (work.Chests.Find(store) is not Chest chest)
            yield break;
        worker.Load.Add(seeds, chest.Take(seeds, worker.Load.Capacity));
        for (Vector3I? next = firstSoil; next is Vector3I soil && worker.Load.CountOf(seeds) > 0;
            next = FindSoil(worker, work, worker.Walker.Cell, seeds, NextCellDistance))
        {
            Vector3I cell = soil + Vector3I.Up;
            yield return new GoStep(cell, work.ListCellsAround(cell, worker.Walker.Cell));
            yield return new WorkStep(cell, SecondsPerPlant);
            // Somebody else may have planted there meanwhile.
            if (!HasRoom(work, seeds.Block!, cell))
                continue;
            worker.Load.Remove(seeds, 1);
            work.Production.AddUsed(seeds.Id, 1);
            work.Blocks.SetBlock(cell, seeds.Block!.Id);
        }
    }
}
