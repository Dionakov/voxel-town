using System;
using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>Digs once at a block, as the player would.</summary>
/// <param name="collect">Takes the drops. Null to throw them away.</param>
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
