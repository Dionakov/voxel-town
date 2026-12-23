using System;
using Godot;

namespace VoxelTown;

/// <summary>Digs once at a block, as the player would, and picks up the drops.</summary>
public class DigStep(Vector3I target, ToolStats tool, BlockDigger digger, IBlockSpace blocks, Action<BlockDigger.DugBlock>? onDug = null) : Step
{
    public override Vector3I? Target => target;

    public override StepResult Tick(Worker worker, double delta)
    {
        if (digger.Dig(delta * worker.WorkSpeed, target, tool).Finished is not BlockDigger.DugBlock dug)
            return StepResult.Running;
        worker.Load.Add(dug.Drops);
        foreach (Vector3I removed in dug.ToRemove)
        {
            blocks.RemoveBlock(removed);
        }
        onDug?.Invoke(dug);
        return StepResult.Done;
    }
}
