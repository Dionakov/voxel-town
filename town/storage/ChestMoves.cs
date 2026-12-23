using System;
using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>Moves items between the bag and a chest. What doesn't fit stays where it was.</summary>
public class ChestMoves(Inventory inventory, Chest chest)
{
    public void Put(ItemDefinition item, int count)
    {
        int available = Math.Min(count, inventory.CountOf(item));
        int leftover = chest.Add(item, available);
        inventory.Remove(item, available - leftover);
    }

    /// <summary>The tools stay with the player, who can still put them one by one for the villagers.</summary>
    public void PutEverything() => PutAll(inventory.ListItems().Where(item => item.Tool == null));

    /// <summary>Only the kinds of items that the chest already has.</summary>
    public void PutSameKinds() => PutAll(inventory.ListItems().Where(item => item.Tool == null && chest.CountOf(item) > 0));

    public void Take(ItemDefinition item, int count)
    {
        int taken = chest.Take(item, count);
        int leftover = inventory.Add(item, taken);
        chest.Add(item, leftover);
    }

    private void PutAll(IEnumerable<ItemDefinition> items)
    {
        foreach (ItemDefinition item in items.ToList())
        {
            Put(item, inventory.CountOf(item));
        }
    }
}
