using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>The chests that people left behind in ruins. Each holds some goods, some money, and plans for a better recipe.</summary>
public class OldChests(IBlockSpace blocks, IReadOnlyList<Loot> loot, ItemCatalog items, Inventory inventory, Purse purse, Progression progression, OldMap map, SeededRandom random)
{
    public static readonly StringName BlockKey = "old_chest";
    public const int MinToxels = 100;
    public const int MaxToxels = 300;
    /// <summary>Kinds of goods in a chest.</summary>
    public const int GoodsPerChest = 2;

    private const string DataDir = "res://exploring/data";

    public static IReadOnlyList<Loot> LoadLoot() => DataFolder.Load<Loot>(DataDir);

    /// <summary>The player gets what is inside, and the empty chest falls apart.</summary>
    public OldChestFind Open(Vector3I position)
    {
        blocks.RemoveBlock(position);
        OldChestFind find = new(PickGoods(), random.NextInt(MinToxels, MaxToxels), progression.LearnBetterRecipe());
        foreach (ItemStack stack in find.Goods)
        {
            inventory.Add(stack.Item, stack.Count);
        }
        purse.Earn(find.Toxels);
        map.FindNext(position);
        return find;
    }

    private List<ItemStack> PickGoods() => loot
        .OrderBy(_ => random.NextFraction())
        .Take(GoodsPerChest)
        .Select(goods => new ItemStack(items.Get(goods.ItemId), random.NextInt(goods.MinCount, goods.MaxCount)))
        .ToList();
}
