using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Sells what the town can spare from its chests. The player does it at the Trade Spot, and merchants do it for the
/// goods that the player marked for sale, as long as their price is good.
/// </summary>
/// <param name="countSpare">Returns how many of an item the town can sell without going below what it keeps.</param>
public class Sales(Trade trade, Chests chests, Func<ItemDefinition, int> countSpare, ProductionLog production, ItemCatalog items)
{
    /// <summary>
    /// Merchants start to sell an item when its price is at least this share of the full price. They stop before the
    /// price falls below LowestRatio.
    /// </summary>
    private const double GoodRatio = 0.9;
    private const double LowestRatio = 0.7;
    private const double SecondsToLoad = 0.5;
    private const double SecondsToSell = 2.0;
    private const string TradeCounterKey = "trade_counter";

    private readonly HashSet<ItemDefinition> _forSale = [];

    /// <summary>Whether the player marked anything for merchants to sell.</summary>
    public bool IsAnythingForSale => _forSale.Count > 0;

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

    public bool IsForSale(ItemDefinition item) => _forSale.Contains(item);

    public void SetForSale(ItemDefinition item, bool isForSale)
    {
        if (isForSale && item.CanBeSold)
        {
            _forSale.Add(item);
        }
        else
        {
            _forSale.Remove(item);
        }
    }

    /// <summary>The errand of a merchant: bring goods from a chest to the counter and sell them.</summary>
    public ErrandChoice FindErrand(Worker merchant, TownWork work)
    {
        if (!IsAnythingForSale)
            return ErrandChoice.None("Nothing is marked for sale in the town screen");
        if (work.FindStation(merchant, TradeCounterKey) is not Vector3I counter)
            return ErrandChoice.None(work.ExplainNoStation(merchant, TradeCounterKey));
        IReadOnlyList<ItemDefinition> goods = ListGoodsToSell();
        if (goods.Count == 0)
            return ErrandChoice.None(_forSale.Any(item => countSpare(item) > 0) ? "The prices are low for now" : "The town can't spare what is for sale");
        return work.FindChest(merchant, chest => chest.CountOf(goods[0]) > 0) is Vector3I store
            ? new Errand("Bringing goods to the Trade Spot", store, BringAndSell(merchant, store, counter, work), IsShared: true)
            : ErrandChoice.None("Can't get to the goods for sale");
    }

    /// <summary>The goods that can be sold now, the most expensive ones first.</summary>
    private IReadOnlyList<ItemDefinition> ListGoodsToSell() => _forSale
        .Where(item => trade.Prices.GetRatio(item) >= GoodRatio && countSpare(item) > 0)
        .OrderByDescending(item => item.Price * trade.Prices.GetRatio(item))
        .ToList();

    private IEnumerable<Step> BringAndSell(Worker merchant, Vector3I store, Vector3I counter, TownWork work)
    {
        yield return new GoStep(store, work.ListCellsAround(store, merchant.Walker.Cell));
        yield return new WorkStep(store, SecondsToLoad);
        if (chests.Find(store) is not Chest chest)
            yield break;
        TakeGoods(chest, merchant.Load);
        yield return new GoStep(counter, work.ListCellsAround(counter, merchant.Walker.Cell));
        yield return new WorkStep(counter, SecondsToSell);
        SellAll(merchant, work);
    }

    private void TakeGoods(Chest chest, Load load)
    {
        foreach (ItemDefinition item in ListGoodsToSell())
        {
            int wanted = Math.Min(countSpare(item), trade.Prices.CountDownTo(LowestRatio, item));
            load.Add(item, chest.Take(item, Math.Min(wanted, load.FreeSpace)));
        }
    }

    private void SellAll(Worker merchant, TownWork work)
    {
        foreach ((ItemDefinition item, int count) in merchant.Load.Counts.ToList())
        {
            merchant.Load.Remove(item, count);
            production.AddUsed(item.Id, count);
            work.AddMade(merchant, Purse.CurrencyId, trade.Sell(item, count));
        }
    }

    /// <summary>How many Toxels the merchants earned during the last day.</summary>
    public int CountEarned() => production.CountMade(Purse.CurrencyId);

    public SalesState GetState() => new(_forSale.Select(item => item.Id.ToString()).ToList());

    public void Restore(SalesState state)
    {
        foreach (ItemDefinition item in state.ItemIds.Select(itemId => items.Find(itemId)).OfType<ItemDefinition>())
        {
            SetForSale(item, true);
        }
    }
}
