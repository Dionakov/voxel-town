using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Digging at a block over time, whoever does it: an ordinary block breaks once, a log fells its whole tree,
/// and a resource node gives its drops again and again. It only reads the world: the caller removes the
/// blocks and collects the drops.
/// </summary>
public class BlockDigger(BlockBreaker breaker, ItemCatalog items, SeededRandom random, Func<Vector3I, BlockId> getBlock)
{
    /// <param name="NodeAnchor">Set when digging at a resource node.</param>
    /// <param name="Ratio">0 to 1.</param>
    /// <param name="Finished">Set on the tick that ends the work.</param>
    public readonly record struct Progress(Vector3I? NodeAnchor, double Ratio, DugBlock? Finished);

    /// <param name="ToRemove">Every block that goes away: none for a resource node, a whole tree for a log.</param>
    public sealed record DugBlock(Vector3I Position, BlockType Type, IReadOnlyList<Vector3I> ToRemove, IReadOnlyList<ItemStack> Drops);

    /// <summary>Looked for once per target: it takes a while.</summary>
    private (Vector3I Position, Tree? Tree)? _targetTree;

    /// <summary>
    /// Any block of a node counts as its anchor: sweeping across the boulder must not start the work over.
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
            return new Progress(nodeAnchor, ratio, null);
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
        return new Progress(nodeAnchor, ratio, new DugBlock(position, blockType, toRemove, drops));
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
