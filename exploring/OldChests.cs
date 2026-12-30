using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>The chests in ruins. Each one contains some goods that fit the place, and the plans of a better recipe.
/// A few contain an old map too, which leads to a chest with much more inside.</summary>
/// <param name="loot">The goods that any old chest can contain.</param>
/// <param name="findTreasures">Returns the goods that the chest at that position always contains.</param>
public class OldChests(
    IBlockSpace blocks,
    IReadOnlyList<Loot> loot,
    Func<Vector3I, IReadOnlyList<Loot>> findTreasures,
    ItemCatalog items,
    Inventory inventory,
    Progression progression,
    OldMap map,
    SeededRandom random)
{
    public static readonly StringName BlockKey = "old_chest";
    /// <summary>How many kinds of goods a chest contains, besides the ones from findTreasures.</summary>
    public const int GoodsPerChest = 2;

    /// <summary>The same for the chest that an old map leads to.</summary>
    public const int GoodsPerMarkedChest = 4;
    /// <summary>How many times more of each kind of goods the chest on an old map contains.</summary>
    private const int MarkedChestRatio = 3;
    private const double MapChance = 0.25;

    private const string DataDir = "res://exploring/data";

    public static IReadOnlyList<Loot> LoadLoot() => DataFolder.Load<Loot>(DataDir);

    /// <summary>Gives the content to the player and removes the chest from the world.</summary>
    public OldChestFind Open(Vector3I position)
    {
        bool isMarked = map.Mark?.Chest == position;
        blocks.RemoveBlock(position);
        if (isMarked)
        {
            map.Clear();
        }
        OldChestFind find = new(PickGoods(position, isMarked), progression.LearnBetterRecipe(), FindMap(position));
        foreach (ItemStack stack in find.Goods)
        {
            inventory.Add(stack.Item, stack.Count);
        }
        return find;
    }

    /// <summary>The place on the map in this chest. Null if there is no map. The player has only one at a time.</summary>
    private MapMark? FindMap(Vector3I position)
    {
        if (map.Mark != null || random.NextFraction() >= MapChance)
            return null;
        map.MarkFarChest(position);
        return map.Mark;
    }

    private List<ItemStack> PickGoods(Vector3I position, bool isMarked)
    {
        IReadOnlyList<Loot> treasures = findTreasures(position);
        IEnumerable<Loot> others = loot
            .Where(goods => treasures.All(treasure => treasure.ItemId != goods.ItemId))
            .OrderBy(_ => random.NextFraction())
            .Take(isMarked ? GoodsPerMarkedChest : GoodsPerChest);
        return treasures.Concat(others).Select(goods => goods.Pick(items, random, isMarked ? MarkedChestRatio : 1)).ToList();
    }
}
