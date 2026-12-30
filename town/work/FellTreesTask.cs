using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Fells the nearest tree, and plants another one of the same kind in its place.</summary>
[Tool]
[GlobalClass]
public partial class FellTreesTask : WorkTask
{
    private const double SecondsToPlant = 1.0;

    public override bool NeedsTool => true;

    public override ErrandChoice FindErrand(Worker worker, TownWork work, Vector3I chest)
    {
        Vector3I? found = work.FindNearest(worker, chest, type => type.IsTrunk, block =>
            !BlockRegistry.GetType(work.Blocks.GetBlock(block + Vector3I.Down)).IsTrunk && Tree.Find(block, work.Blocks.GetBlock) != null);
        if (found is Vector3I log)
            return new Errand("Felling a tree", log, Fell(worker, work, log));
        bool isTreeGrowing = work.FindNearest(worker, chest, type => type.GrowsIntoTree != null) != null;
        return ErrandChoice.None(isTreeGrowing ? "Waiting for the trees to grow" : "No tree nearby. Plant tree seeds on grass or dirt");
    }

    private static IEnumerable<Step> Fell(Worker worker, TownWork work, Vector3I log)
    {
        yield return new GoStep(log, work.ListCellsAround(log, worker.Walker.Cell));
        ItemDefinition? seeds = Tree.Find(log, work.Blocks.GetBlock)?.Loot.Drops
            .Select(drop => work.Items.Get(drop.ItemId))
            .FirstOrDefault(item => item.Block?.GrowsIntoTree != null);
        yield return work.Dig(log, worker.Tool!.Tool!);
        if (seeds == null || !CanPlant())
            yield break;
        yield return new WorkStep(log, SecondsToPlant);
        if (!CanPlant())
            yield break;
        work.Blocks.SetBlock(log, seeds.Block!.Id);
        // The villager throws the seeds of the tree away when the chests have enough, but still plants one.
        if (worker.Load.CountOf(seeds) > 0)
        {
            worker.Load.Remove(seeds, 1);
            work.Production.AddUsed(seeds.Id, 1);
        }

        bool CanPlant() => work.Blocks.GetBlock(log) == BlockId.Air && PlaceRules.CanStandThere(seeds.Block!, log, work.Blocks.GetBlock);
    }
}
