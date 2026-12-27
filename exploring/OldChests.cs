using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// The chests in ruins. Each one contains some goods that fit the place, some money,
/// and the plans of a better recipe.
/// </summary>
/// <param name="loot">The goods that any old chest can contain.</param>
/// <param name="findTreasures">Returns the goods that the chest at that position always contains.</param>
public class OldChests(
    IBlockSpace blocks,
    IReadOnlyList<Loot> loot,
    Func<Vector3I, IReadOnlyList<Loot>> findTreasures,
    ItemCatalog items,
    Inventory inventory,
    Purse purse,
    Progression progression,
    OldMap map,
    SeededRandom random)
{
    public static readonly StringName BlockKey = "old_chest";
    public const int MinToxels = 100;
    public const int MaxToxels = 300;
    /// <summary>How many kinds of goods a chest contains, besides the ones from findTreasures.</summary>
    public const int GoodsPerChest = 2;

    private const string DataDir = "res://exploring/data";

    public static IReadOnlyList<Loot> LoadLoot() => DataFolder.Load<Loot>(DataDir);

    /// <summary>Gives the content to the player and removes the chest from the world.</summary>
    public OldChestFind Open(Vector3I position)
    {
        blocks.RemoveBlock(position);
        OldChestFind find = new(PickGoods(position), random.NextInt(MinToxels, MaxToxels), progression.LearnBetterRecipe());
        foreach (ItemStack stack in find.Goods)
        {
            inventory.Add(stack.Item, stack.Count);
        }
        purse.Earn(find.Toxels);
        map.FindNext(position);
        return find;
    }

    private List<ItemStack> PickGoods(Vector3I position)
    {
        IReadOnlyList<Loot> treasures = findTreasures(position);
        IEnumerable<Loot> others = loot
            .Where(goods => treasures.All(treasure => treasure.ItemId != goods.ItemId))
            .OrderBy(_ => random.NextFraction())
            .Take(GoodsPerChest);
        return treasures.Concat(others).Select(goods => goods.Pick(items, random)).ToList();
    }
}
