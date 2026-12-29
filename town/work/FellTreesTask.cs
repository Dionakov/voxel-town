using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>Plants the fields of trees, then fells the nearest tree, in a field or in the wild.</summary>
[Tool]
[GlobalClass]
public partial class FellTreesTask : WorkTask
{
    public override bool NeedsTool => true;

    public override ErrandChoice FindErrand(Worker worker, TownWork work, Vector3I chest) =>
        Planting.FindErrand(worker, work, chest, SeedsId) ?? FindFelling(worker, work, chest);

    private static ErrandChoice FindFelling(Worker worker, TownWork work, Vector3I chest)
    {
        Vector3I? found = work.FindNearest(worker, chest, type => type.IsTrunk, block =>
            !BlockRegistry.GetType(work.Blocks.GetBlock(block + Vector3I.Down)).IsTrunk && Tree.Find(block, work.Blocks.GetBlock) != null);
        if (found is Vector3I log)
            return new Errand("Felling a tree", log, Fell(worker, work, log));
        bool isTreeGrowing = work.FindNearest(worker, chest, type => type.GrowsIntoTree != null) != null;
        return ErrandChoice.None(isTreeGrowing ? "Waiting for the trees to grow" : "No tree nearby. Make a field with a hoe, and plant a tree seed there");
    }

    private static IEnumerable<Step> Fell(Worker worker, TownWork work, Vector3I log)
    {
        yield return new GoStep(log, work.ListCellsAround(log, worker.Walker.Cell));
        yield return work.Dig(log, worker.Tool!.Tool!);
    }
}
