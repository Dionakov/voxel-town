using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Digs at a block over time, for the player and for villagers. An ordinary block breaks once, a log fells its
/// whole tree, and a resource node gives its drops again and again. This class never changes the world: the
/// caller removes the blocks and collects the drops.
/// </summary>
public class BlockDigger(BlockBreaker breaker, ItemCatalog items, SeededRandom random, Func<Vector3I, BlockId> getBlock)
{
    /// <param name="NodeAnchor">The anchor of the resource node. Null for another block.</param>
    /// <param name="Tree">The tree that falls at the end. Null for another block.</param>
    /// <param name="Ratio">How much of the work is done, from 0 to 1.</param>
    /// <param name="Finished">The result, on the tick when the work ends. Null before.</param>
    public readonly record struct Progress(Vector3I? NodeAnchor, Tree? Tree, double Ratio, DugBlock? Finished);

    /// <param name="ToRemove">The blocks to remove from the world: none for a resource node, the whole tree for a log.</param>
    public sealed record DugBlock(Vector3I Position, BlockType Type, IReadOnlyList<Vector3I> ToRemove, IReadOnlyList<ItemStack> Drops);

    /// <summary>The tree that the target belongs to. It is kept because searching for a tree is slow.</summary>
    private (Vector3I Position, Tree? Tree)? _targetTree;

    /// <summary>
    /// Every block of a resource node counts as its anchor, so that aiming at another part of the
    /// boulder doesn't restart the work.
    /// </summary>
    public Progress Dig(double delta, Vector3I aimedPosition, ToolStats tool)
    {
        Vector3I? nodeAnchor = NodeFootprint.FindAnchor(aimedPosition, getBlock);
        Vector3I position = nodeAnchor ?? aimedPosition;
        BlockType blockType = BlockRegistry.GetType(getBlock(position));
        Tree? tree = FindTree(position);
        bool isFinished = breaker.Update(delta, position, blockType, tool, tree?.Logs.Count ?? 1);
        double ratio = breaker.GetProgressRatio();
        if (!isFinished)
            return new Progress(nodeAnchor, tree, ratio, null);
        if (nodeAnchor == null)
        {
            Stop();
        }
        else
        {
            breaker.StartNextCycle();
        }
        IReadOnlyList<Vector3I> toRemove = nodeAnchor != null ? [] : tree?.Blocks.ToList() ?? ListHalves(position, blockType);
        IReadOnlyList<ItemStack> drops = tree != null
            ? BreakRules.RollTreeDrops(tree, getBlock, tool, items, random)
            : BreakRules.RollDrops(blockType, tool, items, random);
        return new Progress(nodeAnchor, tree, ratio, new DugBlock(position, blockType, toRemove, drops));
    }

    private static IReadOnlyList<Vector3I> ListHalves(Vector3I position, BlockType type) =>
        PairedBlocks.FindOtherHalf(position, type) is Vector3I otherHalf ? [position, otherHalf] : [position];

    public void Stop()
    {
        breaker.Reset();
        _targetTree = null;
    }

    private Tree? FindTree(Vector3I position)
    {
        if (_targetTree?.Position != position)
        {
            _targetTree = (position, Tree.Find(position, getBlock));
        }
        return _targetTree?.Tree;
    }
}
