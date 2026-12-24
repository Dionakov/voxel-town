using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>What the Trade Spot pays. Each sale lowers the price of that item, and time brings it back.</summary>
public class PriceBook
{
    public const double LowestRatio = 0.4;
    /// <summary>Of the full price.</summary>
    public const double RecoveryPerMinute = 0.03;

    /// <summary>1 is the full price. Items that nobody sold lately aren't there.</summary>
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

    /// <summary>What that many would bring now, in Toxels.</summary>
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

    /// <summary>How many can be sold before the price falls below that ratio.</summary>
    public int CountDownTo(double lowestRatio, ItemDefinition item) =>
        Math.Max(Mathf.RoundToInt((GetRatio(item) - lowestRatio) / item.PriceDrop), 0);

    /// <summary>Returns what they bring, in Toxels.</summary>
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
