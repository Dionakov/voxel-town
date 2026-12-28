using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Mines a resource node until the villager can't carry more. Several villagers can share a node.</summary>
[Tool]
[GlobalClass]
public partial class MineTask : WorkTask
{
    [Export]
    public ItemDefinition Pickaxe { get; set; } = null!;

    public override ErrandChoice FindErrand(Worker worker, TownWork work, Vector3I chest)
    {
        string name = Name.ToLower();
        if (work.FindNearest(worker, chest, IsWanted) is Vector3I node)
            return new Errand($"Mining {name}", node, Mine(worker, work, node), IsShared: true);
        return ErrandChoice.None(worker.OutOfReach.Any(target => IsWanted(BlockRegistry.GetType(work.Blocks.GetBlock(target))))
            ? $"Can't get to the {name}"
            : $"No {name} within {TownWork.WorkDistance} blocks of a chest. Put a chest beside {Words.WithArticle(name)} boulder");
    }

    private bool IsWanted(BlockType type) => type.ResourceNode != null && type.Drops.Any(drop => OutputItemIds.Contains(drop.ItemId));

    private IEnumerable<Step> Mine(Worker worker, TownWork work, Vector3I node)
    {
        IEnumerable<Vector3I> cells = NodeFootprint.GetCells(node)
            .SelectMany(cell => work.ListCellsAround(cell, worker.Walker.Cell))
            .Distinct()
            .OrderBy(cell => (cell - worker.Walker.Cell).LengthSquared());
        yield return new GoStep(node, cells);
        while (!worker.Load.IsFull)
        {
            yield return work.Dig(node, worker.ChooseTool(Pickaxe.Tool!));
        }
    }
}
