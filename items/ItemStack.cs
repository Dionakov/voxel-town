using System.Diagnostics;
using Godot;

namespace VoxelTown;

public class ItemStack
{
    public ItemDefinition Item { get; set; }
    public int Count
    {
        get;
        set
        {
            Debug.Assert(value > 0);
            Debug.Assert(value <= Item.MaxStack);
            field = value;
        }
    }

    public ItemStack(ItemDefinition item, int count)
    {
        Debug.Assert(item != null);
        Item = item;
        Count = count;
    }

    public BlockType PlaceableBlock() => Item.Block;

    public ItemStack Duplicate() => new ItemStack(Item, Count);
}
