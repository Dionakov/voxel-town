using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Godot;

namespace VoxelTown;

public static class ItemRegistry
{
    public static string BaseDir { get; set; } = "res://items/data";

    public static Dictionary<StringName, ItemDefinition> Items { get; set; } = [];

    static ItemRegistry()
    {
        List<Resource> itemsArray = ResourceLoader.ListDirectory(BaseDir)
            .Where(file => file.EndsWith(".tres"))
            .Select(file => GD.Load<Resource>(BaseDir + "/" + file))
            .Where(resource => resource is ItemDefinition).ToList();

        Items = [];
        foreach (ItemDefinition item in itemsArray)
        {
            Debug.Assert(Items.GetValueOrDefault(item.Id) == null, $"Cannot register item {item.DisplayName} because id {item.Id} is already taken");
            Items[item.Id] = item;
            if (item.Block != null)
            {
                item.Mesh = BlockMesher.MeshBlock(item.Block);
            }
            else
            {
                item.Mesh = SpriteMesher.MeshTexture(item.Icon);
            }
        }

        foreach (BlockType block in BlockRegistry.BlockTypes)
        {
            foreach (Drop drop in block.Drops)
            {
                AssertDropIsValid(block, drop);
            }
        }
    }

    private static void AssertDropIsValid(BlockType block, Drop drop)
    {
        Debug.Assert(drop != null, $"Block {block.Name} has an empty drop");
        ItemDefinition item = Items.GetValueOrDefault(drop.ItemId);
        Debug.Assert(item != null, $"Block {block.Name} drops item '{drop.ItemId}', which doesn't exist");
        Debug.Assert(0 <= drop.MinCount && drop.MinCount <= drop.MaxCount && drop.MaxCount <= item.MaxStack, $"Block {block.Name} drops {drop.MinCount}..{drop.MaxCount} {drop.ItemId}, needs 0 <= min <= max <= max_stack ({item.MaxStack})");
    }

    public static ItemDefinition GetItem(StringName id) => Items.GetValueOrDefault(id);
}
