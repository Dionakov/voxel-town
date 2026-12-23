using System;
using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>
/// Digging at a block over time, whoever does it: an ordinary block breaks once, a resource node gives its
/// drops again and again. It only reads the world: the caller removes the block and collects the drops.
/// </summary>
public class BlockDigger(BlockBreaker breaker, ItemCatalog items, SeededRandom random, Func<Vector3I, BlockId> getBlock)
{
    /// <param name="NodeAnchor">Set when digging at a resource node.</param>
    /// <param name="Ratio">0 to 1.</param>
    /// <param name="Finished">Set on the tick that ends the work.</param>
    public readonly record struct Progress(Vector3I? NodeAnchor, double Ratio, DugBlock? Finished);

    public sealed record DugBlock(Vector3I Position, BlockType Type, IReadOnlyList<ItemStack> Drops);

    /// <summary>
    /// Any block of a node counts as its anchor: sweeping across the boulder must not start the work over.
    /// </summary>
    public Progress Dig(double delta, Vector3I aimedPosition, ToolStats tool)
    {
        Vector3I? nodeAnchor = NodeFootprint.FindAnchor(aimedPosition, getBlock);
        Vector3I position = nodeAnchor ?? aimedPosition;
        BlockType blockType = BlockRegistry.GetType(getBlock(position));
        bool isFinished = breaker.Update(delta, position, blockType, tool);
        double ratio = breaker.GetProgressRatio();
        if (!isFinished)
            return new Progress(nodeAnchor, ratio, null);
        if (nodeAnchor == null)
        {
            breaker.Reset();
        }
        else
        {
            breaker.StartNextCycle();
        }
        return new Progress(nodeAnchor, ratio, new DugBlock(position, blockType, BreakRules.RollDrops(blockType, tool, items, random)));
    }

    public void Stop() => breaker.Reset();
}
