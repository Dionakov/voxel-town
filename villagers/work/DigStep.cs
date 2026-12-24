using System;
using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>Digs at a block until it breaks or gives its drops once, with the same rules as for the player.</summary>
/// <param name="collect">Receives the drops. Null to throw them away.</param>
public class DigStep(Vector3I target, ToolStats tool, BlockDigger digger, IBlockSpace blocks, Action<Worker, IReadOnlyList<ItemStack>>? collect) : Step
{
    public override Vector3I? Target => target;

    public override StepResult Tick(Worker worker, double delta)
    {
        if (digger.Dig(delta * worker.WorkSpeed, target, tool).Finished is not BlockDigger.DugBlock dug)
            return StepResult.Running;
        collect?.Invoke(worker, dug.Drops);
        foreach (Vector3I removed in dug.ToRemove)
        {
            blocks.RemoveBlock(removed);
        }
        return StepResult.Done;
    }
}
