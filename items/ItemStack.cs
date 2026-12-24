using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace VoxelTown;

/// <summary>Some items of one kind: 1 to MaxStack. An empty slot is null, not a stack of 0.</summary>
public record ItemStack
{
    public ItemDefinition Item { get; }
    public int Count { get; }

    public ItemStack(ItemDefinition item, int count)
    {
        Debug.Assert(count > 0 && count <= item.MaxStack, $"A stack can't hold {count} items");
        Item = item;
        Count = count;
    }

    /// <summary>Divides a number of items into as few stacks as possible. Returns no stacks for a count of 0.</summary>
    public static IEnumerable<ItemStack> Split(ItemDefinition item, int count)
    {
        for (int left = count; left > 0; left -= item.MaxStack)
        {
            yield return new ItemStack(item, Math.Min(left, item.MaxStack));
        }
    }

    public int FreeSpace => Item.MaxStack - Count;

    public ItemStack Plus(int amount) => new(Item, Count + amount);

    /// <summary>The stack with that many items fewer. Null if nothing is left.</summary>
    public ItemStack? Minus(int amount) => amount == Count ? null : new ItemStack(Item, Count - amount);
}
