using System;
using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>
/// The items that a villager or a minecart carries. It can go above its capacity, so that nothing is lost when
/// work gives more than expected.
/// </summary>
/// <param name="handCapacity">How many items fit without a cart.</param>
public class Load(int handCapacity)
{
    private readonly Dictionary<ItemDefinition, int> _counts = [];

    public int CartCapacity { get; set; }
    public int Capacity => handCapacity + CartCapacity;
    public IReadOnlyDictionary<ItemDefinition, int> Counts => _counts;
    public bool IsEmpty => _counts.Count == 0;
    public bool IsFull => FreeSpace == 0;
    private int FreeSpace => Math.Max(Capacity - _counts.Values.Sum(), 0);

    public int CountOf(ItemDefinition item) => _counts.GetValueOrDefault(item);

    public void Add(ItemDefinition item, int count)
    {
        if (count > 0)
        {
            _counts[item] = CountOf(item) + count;
        }
    }

    /// <summary>Removes items, which must be in the load.</summary>
    public void Remove(ItemDefinition item, int count)
    {
        _counts[item] -= count;
        if (_counts[item] == 0)
        {
            _counts.Remove(item);
        }
    }

    /// <summary>Moves what the chest accepts. What doesn't fit stays in the load.</summary>
    public void MoveTo(Chest chest)
    {
        foreach ((ItemDefinition item, int count) in _counts.Where(entry => chest.Accepts(entry.Key)).ToList())
        {
            Remove(item, count - chest.Add(item, count));
        }
    }
}
