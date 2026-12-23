using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Picks what plants give, such as apples or ripe wheat. The plants stay and grow again.</summary>
[Tool]
[GlobalClass]
public partial class PickTask : WorkTask
{
    /// <summary>To the next plant, once at work.</summary>
    private const int NextPlantDistance = 8;

    [Export]
    public double Seconds { get; set; } = 1.0;
    /// <summary>What the villager is doing.</summary>
    [Export]
    public string Activity { get; set; } = "Picking";
    /// <summary>Shown when nothing can be picked.</summary>
    [Export]
    public string NothingReason { get; set; } = "Nothing to pick nearby";

    public override ErrandChoice FindErrand(Worker worker, TownWork work, Vector3I chest) =>
        work.FindNearest(worker, chest, IsRipe) is Vector3I plant ? new Errand(Activity, plant, Pick(worker, work, plant)) : ErrandChoice.None(NothingReason);

    private bool IsRipe(BlockType type) => type.PickDrops.Any(drop => OutputItemIds.Contains(drop.ItemId));

    private IEnumerable<Step> Pick(Worker worker, TownWork work, Vector3I firstPlant)
    {
        for (Vector3I? next = firstPlant; next is Vector3I plant && !worker.Load.IsFull;
            next = work.FindNearest(worker, worker.Walker.Cell, IsRipe, maxDistance: NextPlantDistance))
        {
            yield return new GoStep(plant, work.ListCellsAround(plant, worker.Walker.Cell, reachSideways: 2, reachUp: 5));
            yield return new WorkStep(plant, Seconds / worker.GetToolSpeed(ToolKind));
            BlockType type = BlockRegistry.GetType(work.Blocks.GetBlock(plant));
            if (IsRipe(type))
            {
                work.Collect(worker, BreakRules.RollDrops(type.PickDrops, work.Items, work.Random));
                work.Blocks.SetBlock(plant, BlockRegistry.GetByKey(type.PickedBlock).Id);
            }
        }
    }
}
