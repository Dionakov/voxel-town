using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Villagers fetch the tools and carts for their job from the chests, and bring them back
/// when they no longer need them.
/// </summary>
public class Equipment(StockGoals goals)
{
    /// <summary>
    /// Moves a tool or a cart that the villager no longer needs into their load, so that they bring it to a chest.
    /// </summary>
    public void GiveUpUseless(Worker worker)
    {
        if (worker.Tool != null && !IsUseful(worker.Tool, worker))
        {
            worker.ChangeTool(null);
        }
        if (worker.Cart != null && worker.Job == Jobs.None)
        {
            worker.ChangeCart(null);
        }
    }

    /// <summary>Null if the villager has everything they need, or if the chests have nothing better.</summary>
    public Errand? FindErrand(Worker worker, TownWork work) => FindToolErrand(worker, work) ?? FindCartErrand(worker, work);

    /// <summary>
    /// Whether the villager should keep this tool. In a crew, people keep it during a job that needs no tool, because
    /// they often return to the previous job. Outside a crew, the tool is left for someone else.
    /// </summary>
    private bool IsUseful(ItemDefinition tool, Worker worker)
    {
        ToolKind kind = goals.GetToolKind(worker.Job);
        return tool.Tool!.Kind == kind || (kind == ToolKind.None && worker.CrewId != null);
    }

    /// <summary>Null if no chest has a better tool for the villager's job.</summary>
    private Errand? FindToolErrand(Worker worker, TownWork work)
    {
        ToolKind kind = goals.GetToolKind(worker.Job);
        return kind != ToolKind.None && work.FindChest(worker, chest => FindBetterTool(worker, kind, chest) != null) is Vector3I toolbox
            ? new Errand("Fetching a tool", toolbox, FetchTool(worker, work, kind, toolbox), IsShared: true)
            : null;
    }

    /// <summary>Null if the villager already has a cart, or if no chest has one.</summary>
    private static Errand? FindCartErrand(Worker worker, TownWork work) =>
        worker.Cart == null && worker.Job is not (Jobs.None or Jobs.Foreman) && work.FindChest(worker, chest => FindCart(chest) != null) is Vector3I store
            ? new Errand("Fetching a cart", store, FetchCart(worker, work, store), IsShared: true)
            : null;

    private static ItemDefinition? FindCart(Chest chest) => chest.Counts.Keys.FirstOrDefault(item => item.CartCapacity > 0);

    private static ItemDefinition? FindBetterTool(Worker worker, ToolKind kind, Chest chest) => chest.Counts.Keys
        .Where(item => item.Tool is ToolStats tool && tool.Kind == kind && tool.Speed > worker.GetToolSpeed(kind))
        .MaxBy(item => item.Tool!.Speed);

    private static IEnumerable<Step> FetchTool(Worker worker, TownWork work, ToolKind kind, Vector3I position)
    {
        yield return new GoStep(position, work.ListCellsAround(position, worker.Walker.Cell));
        yield return new WorkStep(position, seconds: 0.5);
        if (work.Chests.Find(position) is Chest chest && FindBetterTool(worker, kind, chest) is ItemDefinition tool)
        {
            chest.Take(tool, 1);
            worker.ChangeTool(tool);
        }
    }

    private static IEnumerable<Step> FetchCart(Worker worker, TownWork work, Vector3I position)
    {
        yield return new GoStep(position, work.ListCellsAround(position, worker.Walker.Cell));
        yield return new WorkStep(position, seconds: 0.5);
        if (work.Chests.Find(position) is Chest chest && FindCart(chest) is ItemDefinition cart)
        {
            chest.Take(cart, 1);
            worker.ChangeCart(cart);
        }
    }
}
