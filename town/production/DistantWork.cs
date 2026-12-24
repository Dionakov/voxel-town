using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Estimates the work of a town while the player is too far away for its villagers to be simulated. Every hour,
/// the chests change by the hourly average of the last day of real work, and so does the player's money.
/// </summary>
public class DistantWork(ProductionLog production, Chests chests, StockGoals goals, Purse purse, ItemCatalog items)
{
    private readonly double _secondsPerHour = production.SecondsPerHour;
    /// <summary>The fractions of items left over from the previous hours, by item id. They are added to the next hour.</summary>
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

    /// <summary>How much the stock of each item changed since the last call. Items without a change are left out.</summary>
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

    /// <summary>
    /// Adds items to the chests, but not above the amount that the town wants to keep, as real villagers would do.
    /// </summary>
    private int Store(ItemDefinition item, int count)
    {
        int room = Math.Max(goals.CountWorthKeeping(item) - chests.CountOf(item), 0);
        return chests.Add(item, Math.Min(count, room));
    }
}
