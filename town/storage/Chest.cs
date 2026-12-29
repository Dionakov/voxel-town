using System;
using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>The content of one chest: any mix of items, up to a total count.</summary>
public class Chest
{
    public const int Capacity = 500;

    private readonly Dictionary<ItemDefinition, int> _counts = [];

    /// <summary>The only kinds of items that villagers bring to this chest. Empty if they bring anything.</summary>
    public IReadOnlyList<ItemDefinition> AcceptedKinds { get; set; } = [];

    public IReadOnlyDictionary<ItemDefinition, int> Counts => _counts;
    public int FreeSpace => Capacity - _counts.Values.Sum();
    public bool IsEmpty => _counts.Count == 0;

    /// <summary>Whether villagers may bring this item. The player can put in anything.</summary>
    public bool Accepts(ItemDefinition item) => AcceptedKinds.Count == 0 || AcceptedKinds.Contains(item);

    public int CountOf(ItemDefinition item) => _counts.GetValueOrDefault(item);

    /// <summary>Returns how many items didn't fit.</summary>
    public int Add(ItemDefinition item, int count)
    {
        int added = Math.Min(count, FreeSpace);
        if (added > 0)
        {
            _counts[item] = CountOf(item) + added;
        }
        return count - added;
    }

    /// <summary>Returns how many items were taken: count, or fewer if the chest didn't have that many.</summary>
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
