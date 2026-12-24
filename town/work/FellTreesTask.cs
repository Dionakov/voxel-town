using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Fells the nearest tree and plants a seed in its place. If there are no trees left, plants new ones in rows.</summary>
[Tool]
[GlobalClass]
public partial class FellTreesTask : WorkTask
{
    [Export]
    public ItemDefinition Axe { get; set; } = null!;

    /// <summary>The distance between two trees of a row, in blocks.</summary>
    private const int RowSpacing = 5;
    /// <summary>
    /// The smallest distance from a planted tree to the chest, in blocks. It keeps room
    /// for the town around the chest.
    /// </summary>
    private const int MinPlantingDistance = 12;
    private const int MaxPlantingDistance = 32;
    private const int HeightOfATree = 8;
    private const string WaitingForTrees = "Waiting for the trees to grow";

    public override ErrandChoice FindErrand(Worker worker, TownWork work, Vector3I chest)
    {
        Vector3I? found = work.FindNearest(worker, chest, type => type.IsTrunk, block =>
            !BlockRegistry.GetType(work.Blocks.GetBlock(block + Vector3I.Down)).IsTrunk && Tree.Find(block, work.Blocks.GetBlock) != null);
        return found is Vector3I log ? new Errand("Felling a tree", log, Fell(worker, work, log)) : FindPlanting(worker, work, chest);
    }

    private static ErrandChoice FindPlanting(Worker worker, TownWork work, Vector3I chest)
    {
        if (work.Chests.FindNearest(worker.Walker.Cell, (_, content) => FindSeeds(content.Counts.Keys) != null) is not Vector3I store)
            return ErrandChoice.None(HasSeedling(worker, work, chest) ? WaitingForTrees : "No tree nearby, and no seeds in the chests");
        Vector3I? ground = work.FindNearest(worker, chest, type => type.Ground == GroundKind.Soil, block => IsForATree(work, chest, block), MaxPlantingDistance);
        return ground is Vector3I soil
            ? new Errand("Planting a tree", soil + Vector3I.Up, Plant(worker, work, store, soil + Vector3I.Up))
            : ErrandChoice.None(WaitingForTrees);
    }

    private static bool HasSeedling(Worker worker, TownWork work, Vector3I chest) => work.FindNearest(worker, chest, type => type.GrowsIntoTree != null) != null;

    private static bool IsForATree(TownWork work, Vector3I chest, Vector3I soil)
    {
        bool isInARow = soil.X % RowSpacing == 0 && soil.Z % RowSpacing == 0;
        if (!isInARow || (soil - chest).LengthSquared() < MinPlantingDistance * MinPlantingDistance)
            return false;
        IEnumerable<Vector3I> around =
            from x in Enumerable.Range(-1, 3)
            from z in Enumerable.Range(-1, 3)
            from y in Enumerable.Range(1, HeightOfATree)
            select soil + new Vector3I(x, y, z);
        return around.All(cell => IsEmpty(work.Blocks.GetBlock(cell)));

        static bool IsEmpty(BlockId block) => block == BlockId.Air || (BlockRegistry.GetType(block) is { IsReplaceable: true, IsFixture: false });
    }

    private static ItemDefinition? FindSeeds(IEnumerable<ItemDefinition> items) => items.FirstOrDefault(item => item.Block?.GrowsIntoTree != null);

    private static IEnumerable<Step> Plant(Worker worker, TownWork work, Vector3I store, Vector3I cell)
    {
        yield return new GoStep(store, work.ListCellsAround(store, worker.Walker.Cell));
        if (work.Chests.Find(store) is not Chest chest || FindSeeds(chest.Counts.Keys) is not ItemDefinition seeds)
            yield break;
        worker.Load.Add(seeds, chest.Take(seeds, 1));
        yield return new GoStep(cell, work.ListCellsAround(cell, worker.Walker.Cell));
        yield return PlantStep(cell);
        PutSeeds(worker, work, seeds, cell);
    }

    private static WorkStep PlantStep(Vector3I cell) => new(cell, seconds: 1.0);

    private static void PutSeeds(Worker worker, TownWork work, ItemDefinition seeds, Vector3I cell)
    {
        worker.Load.Remove(seeds, 1);
        work.Production.AddUsed(seeds.Id, 1);
        work.Blocks.SetBlock(cell, seeds.Block!.Id);
    }

    private IEnumerable<Step> Fell(Worker worker, TownWork work, Vector3I log)
    {
        yield return new GoStep(log, work.ListCellsAround(log, worker.Walker.Cell));
        yield return work.Dig(log, worker.ChooseTool(Axe.Tool!));
        if (FindSeeds(worker.Load.Counts.Keys) is not ItemDefinition seeds || !PlaceRules.CanStandThere(seeds.Block!, log, work.Blocks.GetBlock))
            yield break;
        yield return PlantStep(log);
        PutSeeds(worker, work, seeds, log);
    }
}
