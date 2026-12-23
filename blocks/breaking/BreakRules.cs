using System.Collections.Generic;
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

    public static List<ItemStack> RollDrops(BlockType block, ToolStats tool, ItemCatalog items, RandomNumberGenerator rng)
    {
        List<ItemStack> stacks = [];
        if (!CanHarvest(block, tool))
            return stacks;
        foreach (Drop drop in block.Drops)
        {
            if (rng.Randf() >= drop.Chance)
                continue;
            int count = rng.RandiRange(drop.MinCount, drop.MaxCount);
            if (count > 0)
            {
                stacks.Add(new ItemStack(items.Find(drop.ItemId), count));
            }
        }
        return stacks;
    }
}
