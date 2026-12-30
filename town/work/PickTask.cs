using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Plants the fields of its crop, then picks what plants give, such as apples or ripe wheat. The plants stay and grow
/// again.
/// </summary>
[Tool]
[GlobalClass]
public partial class PickTask : WorkTask
{
    /// <summary>How far the villager goes from one plant to the next, in blocks.</summary>
    private const int NextPlantDistance = 8;

    [Export]
    public double Seconds { get; set; } = 1.0;
    /// <summary>What the villager is doing, to show the player.</summary>
    [Export]
    public string Activity { get; set; } = "Picking";
    /// <summary>The reason shown when there is nothing to pick.</summary>
    [Export]
    public string NothingReason { get; set; } = "Nothing to pick nearby";

    public override string DescribeTime(Func<Recipe, bool> isRecipeUnlocked)
    {
        double seconds = BlockRegistry.BlockTypes.Where(IsRipe).Max(type => Growth.GetSecondsToRipe(BlockRegistry.GetByKey(type.PickedBlock)));
        return $"ripe again in {Words.FormatSeconds(seconds)}";
    }

    public override ErrandChoice FindErrand(Worker worker, TownWork work, Vector3I chest) =>
        Planting.FindErrand(worker, work, chest, SeedsId) ?? FindPicking(worker, work, chest);

    private ErrandChoice FindPicking(Worker worker, TownWork work, Vector3I chest) =>
        work.FindNearest(worker, chest, IsRipe) is Vector3I plant ? new Errand(Activity, plant, Pick(worker, work, plant)) : ErrandChoice.None(NothingReason);

    private bool IsRipe(BlockType type) => type.PickDrops.Any(drop => OutputItemIds.Contains(drop.ItemId));

    /// <summary>Whether the plant stands in a field that has another crop now.</summary>
    private bool IsUnwanted(TownWork work, Vector3I plant) =>
        BlockRegistry.GetType(work.Blocks.GetBlock(plant + Vector3I.Down)) is { IsFarmland: true } soil && soil.Crop != SeedsId;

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
                work.Blocks.SetBlock(plant, IsUnwanted(work, plant) ? BlockId.Air : BlockRegistry.GetByKey(type.PickedBlock).Id);
            }
        }
    }
}
