using System;
using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>Sells what the town can spare from its chests, at the Trade Spot.</summary>
/// <param name="countSpare">Returns how many of an item the town can sell without going below what it keeps.</param>
public class Sales(Trade trade, Chests chests, Func<ItemDefinition, int> countSpare, ProductionLog production)
{
    /// <summary>What the player can sell from the chests, by name.</summary>
    public IReadOnlyList<ItemDefinition> ListSpare() => chests.All.Values
        .SelectMany(chest => chest.Counts.Keys)
        .Distinct()
        .Where(item => item.CanBeSold && countSpare(item) > 0)
        .OrderBy(item => item.DisplayName)
        .ToList();

    public int CountSpare(ItemDefinition item) => countSpare(item);

    /// <summary>Sells goods straight from the chests, at most what the town can spare. Nobody has to carry them.</summary>
    public void SellFromChests(ItemDefinition item, int count)
    {
        int sold = chests.Take(item, Math.Min(count, countSpare(item)));
        production.AddUsed(item.Id, sold);
        trade.Sell(item, sold);
    }
}
