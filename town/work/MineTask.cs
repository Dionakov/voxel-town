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
        Vector3I? found = work.FindNearest(worker, chest, type => type.ResourceNode != null && type.Drops.Any(drop => OutputItemIds.Contains(drop.ItemId)));
        return found is Vector3I node ? new Errand($"Mining {Name.ToLower()}", node, Mine(worker, work, node), IsShared: true) : ErrandChoice.None($"No resource node nearby for: {Name.ToLower()}");
    }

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
