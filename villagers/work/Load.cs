using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>What a villager carries. Work can give a little more than the villager would pick up: nothing is lost.</summary>
/// <param name="handCapacity">In items, without a cart.</param>
public class Load(int handCapacity)
{
    private readonly Dictionary<ItemDefinition, int> _counts = [];

    public int CartCapacity { get; set; }
    public int Capacity => handCapacity + CartCapacity;
    public IReadOnlyDictionary<ItemDefinition, int> Counts => _counts;
    public bool IsEmpty => _counts.Count == 0;
    public bool IsFull => _counts.Values.Sum() >= Capacity;

    public int CountOf(ItemDefinition item) => _counts.GetValueOrDefault(item);

    public void Add(ItemDefinition item, int count)
    {
        if (count > 0)
        {
            _counts[item] = CountOf(item) + count;
        }
    }

    public void Add(IEnumerable<ItemStack> stacks)
    {
        foreach (ItemStack stack in stacks)
        {
            Add(stack.Item, stack.Count);
        }
    }

    /// <summary>The items must be there.</summary>
    public void Remove(ItemDefinition item, int count)
    {
        _counts[item] -= count;
        if (_counts[item] == 0)
        {
            _counts.Remove(item);
        }
    }

    /// <summary>What doesn't fit stays in the load.</summary>
    public void MoveTo(Chest chest)
    {
        foreach ((ItemDefinition item, int count) in _counts.ToList())
        {
            Remove(item, count - chest.Add(item, count));
        }
    }
}
