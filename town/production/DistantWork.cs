using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Keeps a town going while the player is too far for its people to be there: every hour, the chests change
/// as in an hour of the last day that people really worked. Merchants earn what they earned then.
/// </summary>
public class DistantWork(ProductionLog production, Chests chests, StockGoals goals, Purse purse, ItemCatalog items)
{
    private readonly double _secondsPerHour = production.SecondsPerHour;
    /// <summary>What is less than one piece, for the next hour.</summary>
    private readonly Dictionary<StringName, double> _remainders = [];
    private readonly Dictionary<ItemDefinition, int> _changes = [];
    private double _seconds;

    public void Tick(double delta)
    {
        _seconds += delta;
        while (_seconds >= _secondsPerHour)
        {
            _seconds -= _secondsPerHour;
            WorkForAnHour();
        }
    }

    /// <summary>How the stock changed since the last call, without what stayed the same.</summary>
    public IReadOnlyDictionary<ItemDefinition, int> TakeChanges()
    {
        Dictionary<ItemDefinition, int> changes = _changes.Where(change => change.Value != 0).ToDictionary();
        _changes.Clear();
        return changes;
    }

    private void WorkForAnHour()
    {
        foreach (StringName itemId in production.ListItems())
        {
            double wanted = (double)(production.CountMade(itemId) - production.CountUsed(itemId)) / ProductionLog.HoursPerDay + _remainders.GetValueOrDefault(itemId);
            int count = (int)wanted;
            _remainders[itemId] = wanted - count;
            if (itemId == Purse.CurrencyId)
            {
                purse.Earn(count);
            }
            else if (count != 0 && items.Find(itemId) is ItemDefinition item)
            {
                int changed = count > 0 ? Store(item, count) : -chests.Take(item, -count);
                _changes[item] = _changes.GetValueOrDefault(item) + changed;
            }
        }
    }

    /// <summary>As people do, up to what the town wants to keep.</summary>
    private int Store(ItemDefinition item, int count)
    {
        int room = Math.Max(goals.CountWorthKeeping(item) - chests.CountOf(item), 0);
        return chests.Add(item, Math.Min(count, room));
    }
}
