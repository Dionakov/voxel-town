using System;
using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>What one chest holds: any mix of items, up to a total.</summary>
public class Chest
{
    public const int Capacity = 500;

    private readonly Dictionary<ItemDefinition, int> _counts = [];

    public IReadOnlyDictionary<ItemDefinition, int> Counts => _counts;
    public int FreeSpace => Capacity - _counts.Values.Sum();
    public bool IsEmpty => _counts.Count == 0;

    public int CountOf(ItemDefinition item) => _counts.GetValueOrDefault(item);

    /// <summary>Returns how many didn't fit.</summary>
    public int Add(ItemDefinition item, int count)
    {
        int added = Math.Min(count, FreeSpace);
        if (added > 0)
        {
            _counts[item] = CountOf(item) + added;
        }
        return count - added;
    }

    /// <summary>Returns how many there were to take, up to count.</summary>
    public int Take(ItemDefinition item, int count)
    {
        int taken = Math.Min(count, CountOf(item));
        if (taken == CountOf(item))
        {
            _counts.Remove(item);
        }
        else
        {
            _counts[item] -= taken;
        }
        return taken;
    }
}
