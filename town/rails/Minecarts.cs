using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>All the minecarts of a town. They keep running where the world isn't loaded.</summary>
public class Minecarts
{
    private readonly Rails _rails;
    private readonly ItemCatalog _items;
    private readonly Dictionary<Vector3I, Minecart> _minecarts = [];

    public Minecarts(Fixtures fixtures, Rails rails, ItemCatalog items)
    {
        _rails = rails;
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

    /// <summary>The minecarts by the position of their block.</summary>
    public IReadOnlyDictionary<Vector3I, Minecart> All => _minecarts;

    /// <summary>How many items the minecarts of this town have brought to other chests so far.</summary>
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

    /// <summary>Restores the loads. Every minecart starts again from its home, wherever it was when the game was saved.</summary>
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
        Minecart minecart = new(position, _rails);
        minecart.Unloaded += count => CarriedCount += count;
        _minecarts[position] = minecart;
    }
}
