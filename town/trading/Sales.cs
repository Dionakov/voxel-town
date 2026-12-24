using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>What merchants sell at the Trade Spot: the goods that the player marked, as long as the town can spare them and they bring a good price.</summary>
/// <param name="countSpare">How many of an item the town can do without.</param>
public class Sales(Trade trade, Chests chests, Func<ItemDefinition, int> countSpare, ProductionLog production, ItemCatalog items)
{
    /// <summary>Of the full price. Merchants wait until it is that high, and stop before it falls below the lowest.</summary>
    public const double GoodRatio = 0.9;
    public const double LowestRatio = 0.7;
    private const double SecondsToLoad = 0.5;
    private const double SecondsToSell = 2.0;
    private const string TradeCounterKey = "trade_counter";

    private readonly HashSet<ItemDefinition> _forSale = [];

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

    /// <summary>What a merchant does: brings goods from a chest to the counter.</summary>
    public ErrandChoice FindErrand(Worker merchant, TownWork work)
    {
        if (_forSale.Count == 0)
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

    /// <summary>The ones that bring the most first.</summary>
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

    /// <summary>In the last day.</summary>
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
