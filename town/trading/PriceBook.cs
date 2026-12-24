using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>The prices at the Trade Spot. Each sale lowers the price of that item, and the price recovers over time.</summary>
public class PriceBook
{
    public const double LowestRatio = 0.4;
    /// <summary>How much of its full price an item regains each minute.</summary>
    private const double RecoveryPerMinute = 0.03;

    /// <summary>
    /// The current price of each item divided by its full price, by item id. Items at their full price are left out.
    /// </summary>
    private readonly Dictionary<StringName, double> _ratios = [];

    public IReadOnlyDictionary<StringName, double> Ratios => _ratios;

    public void Restore(IReadOnlyDictionary<StringName, double> ratios)
    {
        foreach ((StringName itemId, double ratio) in ratios)
        {
            _ratios[itemId] = Mathf.Clamp(ratio, LowestRatio, 1.0);
        }
    }

    public double GetRatio(ItemDefinition item) => _ratios.GetValueOrDefault(item.Id, 1.0);

    /// <summary>
    /// What the player would get for that many items now, in Toxels. Each item lowers the price of the next one.
    /// </summary>
    public int Quote(ItemDefinition item, int count)
    {
        double ratio = GetRatio(item);
        double total = 0.0;
        for (int index = 0; index < count; index++)
        {
            total += item.Price * ratio;
            ratio = Lower(item, ratio);
        }
        return Mathf.RoundToInt(total);
    }

    /// <summary>How many items can be sold before the price falls below lowestRatio of the full price.</summary>
    public int CountDownTo(double lowestRatio, ItemDefinition item) =>
        Math.Max(Mathf.RoundToInt((GetRatio(item) - lowestRatio) / item.PriceDrop), 0);

    /// <summary>Lowers the price, and returns what the items sold for, in Toxels.</summary>
    public int Sell(ItemDefinition item, int count)
    {
        int total = Quote(item, count);
        for (int index = 0; index < count; index++)
        {
            _ratios[item.Id] = Lower(item, GetRatio(item));
        }
        return total;
    }

    public void Tick(double delta)
    {
        foreach ((StringName itemId, double ratio) in _ratios.ToList())
        {
            _ratios[itemId] = ratio + RecoveryPerMinute * delta / 60.0;
            if (_ratios[itemId] >= 1.0)
            {
                _ratios.Remove(itemId);
            }
        }
    }

    private static double Lower(ItemDefinition item, double ratio) => Math.Max(ratio - item.PriceDrop, LowestRatio);
}
