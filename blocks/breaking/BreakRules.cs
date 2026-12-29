using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

public static class BreakRules
{
    public const double CannotHarvestTimeRatio = 3.0;

    public static double BreakSeconds(BlockType block, ToolStats tool)
    {
        double timeToBreak = block.GetHardness();
        if (block.ToolKind == tool.Kind)
        {
            timeToBreak /= tool.Speed;
        }
        if (!CanHarvest(block, tool))
        {
            timeToBreak *= CannotHarvestTimeRatio;
        }
        return timeToBreak;
    }

    public static bool CanHarvest(BlockType block, ToolStats tool) => !block.NeedsTool || block.ToolKind == tool.Kind;

    public static IReadOnlyList<ItemStack> RollDrops(BlockType block, ToolStats tool, ItemCatalog items, SeededRandom rng)
    {
        return CanHarvest(block, tool) ? RollDrops(block.Drops, items, rng) : [];
    }

    /// <summary>The drops of all the logs together, and the loot of the tree.</summary>
    public static IReadOnlyList<ItemStack> RollTreeDrops(Tree tree, Func<Vector3I, BlockId> getBlock, ToolStats tool, ItemCatalog items, SeededRandom rng) =>
        Merge(tree.Logs
            .SelectMany(log => RollDrops(BlockRegistry.GetType(getBlock(log)), tool, items, rng))
            .Concat(RollDrops(tree.Loot.Drops, items, rng)));

    /// <summary>What the player gets by picking all these plants or leaves at once.</summary>
    public static IReadOnlyList<ItemStack> RollPickDrops(IEnumerable<BlockType> blocks, ItemCatalog items, SeededRandom rng) =>
        Merge(blocks.SelectMany(block => RollDrops(block.PickDrops, items, rng)));

    /// <summary>Puts items of the same kind together in as few stacks as possible.</summary>
    private static IReadOnlyList<ItemStack> Merge(IEnumerable<ItemStack> stacks) =>
        stacks
            .GroupBy(stack => stack.Item, stack => stack.Count)
            .SelectMany(counts => ItemStack.Split(counts.Key, counts.Sum()))
            .ToList();

    public static IReadOnlyList<ItemStack> RollDrops(IEnumerable<Drop> drops, ItemCatalog items, SeededRandom rng)
    {
        List<ItemStack> stacks = [];
        foreach (Drop drop in drops)
        {
            if (rng.NextFraction() >= drop.Chance)
                continue;
            int count = rng.NextInt(drop.MinCount, drop.MaxCount);
            if (count > 0)
            {
                stacks.Add(new ItemStack(items.Get(drop.ItemId), count));
            }
        }
        return stacks;
    }
}
