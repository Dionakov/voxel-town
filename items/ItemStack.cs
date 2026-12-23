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

    /// <summary>As few stacks as possible. None for a count of 0.</summary>
    public static IEnumerable<ItemStack> Split(ItemDefinition item, int count)
    {
        for (int left = count; left > 0; left -= item.MaxStack)
        {
            yield return new ItemStack(item, Math.Min(left, item.MaxStack));
        }
    }

    public int FreeSpace => Item.MaxStack - Count;

    public ItemStack Plus(int amount) => new(Item, Count + amount);

    /// <summary>Null when nothing is left.</summary>
    public ItemStack? Minus(int amount) => amount == Count ? null : new(Item, Count - amount);
}
