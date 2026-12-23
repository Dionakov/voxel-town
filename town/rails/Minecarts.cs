using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Every minecart of the town. They also run where the world isn't loaded.</summary>
public class Minecarts
{
    private readonly Rails _rails;
    private readonly Chests _chests;
    private readonly ItemCatalog _items;
    private readonly Dictionary<Vector3I, Minecart> _minecarts = [];

    public Minecarts(Fixtures fixtures, Rails rails, Chests chests, ItemCatalog items)
    {
        _rails = rails;
        _chests = chests;
        _items = items;
        foreach (Vector3I position in fixtures.Find(Rails.MinecartKey))
        {
            Add(position);
        }
        fixtures.Added += (position, type) =>
        {
            if (type.Key == Rails.MinecartKey)
            {
                Add(position);
            }
        };
        fixtures.Removed += position => _minecarts.Remove(position);
    }

    /// <summary>By the position of their block.</summary>
    public IReadOnlyDictionary<Vector3I, Minecart> All => _minecarts;

    /// <summary>How many goods they brought to another chest, since the first one.</summary>
    public int CarriedCount { get; private set; }

    public Minecart? Find(Vector3I position) => _minecarts.GetValueOrDefault(position);

    public void Tick(double delta)
    {
        foreach (Minecart minecart in _minecarts.Values)
        {
            minecart.Tick(delta);
        }
    }

    public MinecartsState GetState() => new(CarriedCount, _minecarts.ToDictionary(
        entry => entry.Key,
        entry => (IReadOnlyList<SavedStack>)entry.Value.Load.Counts.Select(content => new SavedStack(content.Key.Id, content.Value)).ToList()));

    /// <summary>They start again from home, with what they carried.</summary>
    public void Restore(MinecartsState state)
    {
        CarriedCount = state.CarriedCount;
        foreach ((Vector3I position, IReadOnlyList<SavedStack> load) in state.Loads)
        {
            foreach (SavedStack stack in load)
            {
                if (_items.Find(stack.ItemId) is ItemDefinition item)
                {
                    Find(position)?.Load.Add(item, stack.Count);
                }
            }
        }
    }

    private void Add(Vector3I position)
    {
        Minecart minecart = new(position, _rails, _chests);
        minecart.Unloaded += count => CarriedCount += count;
        _minecarts[position] = minecart;
    }
}
