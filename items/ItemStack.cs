using System.Diagnostics;

namespace VoxelTown;

/// <summary>Some items of one kind: 1 to MaxStack. An empty slot is null, not a stack of 0.</summary>
public record ItemStack
{
    public ItemDefinition Item { get; }
    public int Count { get; }

    public ItemStack(ItemDefinition item, int count)
    {
        Debug.Assert(item != null);
        Debug.Assert(count > 0 && count <= item.MaxStack, $"A stack can't hold {count} items");
        Item = item;
        Count = count;
    }

    public int FreeSpace => Item.MaxStack - Count;

    public ItemStack Plus(int amount) => new(Item, Count + amount);

    /// <summary>Null when nothing is left.</summary>
    public ItemStack Minus(int amount) => amount == Count ? null : new(Item, Count - amount);
}
