using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Fells the nearest tree, and plants a seed in its place.</summary>
[Tool]
[GlobalClass]
public partial class FellTreesTask : WorkTask
{
    [Export]
    public ItemDefinition Axe { get; set; } = null!;

    public override ErrandChoice FindErrand(Worker worker, TownWork work, Vector3I chest)
    {
        Vector3I? found = work.FindNearest(worker, chest, type => type.IsTrunk, log =>
            !BlockRegistry.GetType(work.Blocks.GetBlock(log + Vector3I.Down)).IsTrunk && Tree.Find(log, work.Blocks.GetBlock) != null);
        return found is Vector3I log ? new Errand("Felling a tree", log, Fell(worker, work, log)) : ErrandChoice.None("No tree nearby");
    }

    private IEnumerable<Step> Fell(Worker worker, TownWork work, Vector3I log)
    {
        yield return new GoStep(work.ListCellsAround(log, worker.Walker.Cell));
        yield return work.Dig(log, worker.ChooseTool(Axe.Tool!));
        ItemDefinition? seeds = worker.Load.Counts.Keys.FirstOrDefault(item => item.Block?.GrowsIntoTree != null);
        if (seeds == null || !PlaceRules.CanStandThere(seeds.Block!, log, work.Blocks.GetBlock))
            yield break;
        yield return new WorkStep(log, seconds: 1.0);
        worker.Load.Remove(seeds, 1);
        work.Production.AddUsed(seeds.Id, 1);
        work.Blocks.SetBlock(log, seeds.Block!.Id);
    }
}
