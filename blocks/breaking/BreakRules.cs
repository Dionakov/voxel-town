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

    /// <summary>
    /// The drops of all the logs together, and the loot of the tree. Items of the same kind are put
    /// together in as few stacks as possible.
    /// </summary>
    public static IReadOnlyList<ItemStack> RollTreeDrops(Tree tree, Func<Vector3I, BlockId> getBlock, ToolStats tool, ItemCatalog items, SeededRandom rng) =>
        tree.Logs
            .SelectMany(log => RollDrops(BlockRegistry.GetType(getBlock(log)), tool, items, rng))
            .Concat(RollDrops(tree.Loot.Drops, items, rng))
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
