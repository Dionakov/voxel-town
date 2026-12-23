using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Every item of the game.</summary>
public class ItemCatalog
{
    private const string DataDir = "res://items/data";

    private readonly Dictionary<StringName, ItemDefinition> _itemsById;
    private readonly Dictionary<BlockType, ItemDefinition> _itemsByBlock;

    public ItemCatalog(IEnumerable<ItemDefinition> items)
    {
        // Throws if two items have the same id.
        _itemsById = items.ToDictionary(item => item.Id);
        _itemsByBlock = _itemsById.Values.Where(item => item.Block != null).ToDictionary(item => item.Block!);
    }

    public IReadOnlyCollection<ItemDefinition> All => _itemsById.Values;

    /// <summary>Null if there's no such item.</summary>
    public ItemDefinition? Find(StringName id) => _itemsById.GetValueOrDefault(id);

    /// <summary>For an id written in the code or in the game's data. Throws if there's no such item.</summary>
    public ItemDefinition Get(StringName id) => _itemsById[id];

    /// <summary>The item that places this block. Null for a block that nobody can carry.</summary>
    public ItemDefinition? FindFor(BlockType block) => _itemsByBlock.GetValueOrDefault(block);

    public static ItemCatalog Load()
    {
        BlockRegistry.EnsureLoaded();
        ItemCatalog catalog = new(ResourceLoader.ListDirectory(DataDir)
            .Where(file => file.EndsWith(".tres"))
            .Select(file => GD.Load<ItemDefinition>($"{DataDir}/{file}")));
        foreach (ItemDefinition item in catalog.All)
        {
            item.Mesh = MeshItem(item);
        }
        foreach (BlockType block in BlockRegistry.BlockTypes)
        {
            foreach (Drop drop in block.Drops)
            {
                catalog.AssertDropIsValid(block, drop);
            }
        }
        return catalog;
    }

    private static Mesh? MeshItem(ItemDefinition item)
    {
        if (item.LooksLikeBlock)
            return BlockMesher.MeshBlock(item.Block!);
        return item.Icon != null ? SpriteMesher.MeshTexture(item.Icon) : null;
    }

    private void AssertDropIsValid(BlockType block, Drop drop)
    {
        Debug.Assert(drop != null, $"Block {block.Name} has an empty drop");
        ItemDefinition? item = Find(drop.ItemId);
        Debug.Assert(item != null, $"Block {block.Name} drops item '{drop.ItemId}', which doesn't exist");
        Debug.Assert(0 <= drop.MinCount && drop.MinCount <= drop.MaxCount && drop.MaxCount <= item.MaxStack, $"Block {block.Name} drops {drop.MinCount}..{drop.MaxCount} {drop.ItemId}, needs 0 <= min <= max <= max_stack ({item.MaxStack})");
    }
}
