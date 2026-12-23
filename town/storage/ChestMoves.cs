using System;
using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>Moves items between the bag and a chest. What doesn't fit stays where it was.</summary>
public class ChestMoves(Inventory inventory, Chest chest)
{
    /// <summary>What can go in the chest. The tools stay with the player.</summary>
    public IEnumerable<ItemDefinition> ListBag() => inventory.ListItems().Where(item => item.Tool == null);

    public void Put(ItemDefinition item, int count)
    {
        int available = Math.Min(count, inventory.CountOf(item));
        int leftover = chest.Add(item, available);
        inventory.Remove(item, available - leftover);
    }

    public void PutEverything() => PutAll(ListBag());

    /// <summary>Only the kinds of items that the chest already has.</summary>
    public void PutSameKinds() => PutAll(ListBag().Where(item => chest.CountOf(item) > 0));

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
