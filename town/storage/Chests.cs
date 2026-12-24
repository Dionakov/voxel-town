using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Every chest that was put down. Together they hold the town's stock.</summary>
public class Chests
{
    public const string BlockKey = "chest";

    private readonly ItemCatalog _items;
    private readonly Dictionary<Vector3I, Chest> _chests = [];

    public Chests(Fixtures fixtures, ItemCatalog items)
    {
        _items = items;
        foreach (Vector3I position in fixtures.Find(BlockKey))
        {
            _chests[position] = new Chest();
        }
        fixtures.Added += (position, type) =>
        {
            if (type.Key == BlockKey)
            {
                _chests[position] = new Chest();
            }
        };
        fixtures.Removed += position => _chests.Remove(position);
    }

    public IReadOnlyDictionary<Vector3I, Chest> All => _chests;

    /// <summary>Null if there's no chest there.</summary>
    public Chest? Find(Vector3I position) => _chests.GetValueOrDefault(position);

    /// <summary>In all the chests together.</summary>
    public int CountOf(ItemDefinition item) => _chests.Values.Sum(chest => chest.CountOf(item));

    /// <summary>Into any of them. Returns how many fit.</summary>
    public int Add(ItemDefinition item, int count)
    {
        int added = 0;
        foreach (Chest chest in _chests.Values)
        {
            added += count - added - chest.Add(item, count - added);
        }
        return added;
    }

    /// <summary>Into any of them. What doesn't fit stays in the load. Returns how many did.</summary>
    public int Unload(Load load)
    {
        int unloaded = 0;
        foreach ((ItemDefinition item, int count) in load.Counts.ToList())
        {
            int added = Add(item, count);
            load.Remove(item, added);
            unloaded += added;
        }
        return unloaded;
    }

    /// <summary>Out of any of them. Returns how many there were to take, up to count.</summary>
    public int Take(ItemDefinition item, int count)
    {
        int taken = 0;
        foreach (Chest chest in _chests.Values)
        {
            taken += chest.Take(item, count - taken);
        }
        return taken;
    }

    /// <summary>Null if no chest will do.</summary>
    public Vector3I? FindNearest(Vector3I from, Func<Vector3I, Chest, bool> willDo) => _chests
        .Where(entry => willDo(entry.Key, entry.Value))
        .OrderBy(entry => (entry.Key - from).LengthSquared())
        .Select(entry => (Vector3I?)entry.Key)
        .FirstOrDefault();

    public ChestsState GetState() => new(_chests.ToDictionary(
        entry => entry.Key,
        entry => (IReadOnlyList<SavedStack>)entry.Value.Counts.Select(content => new SavedStack(content.Key.Id, content.Value)).ToList()));

    /// <summary>The chests themselves come back with the world's edits.</summary>
    public void Restore(ChestsState state)
    {
        foreach ((Vector3I position, IReadOnlyList<SavedStack> content) in state.Contents)
        {
            foreach (SavedStack stack in content)
            {
                if (_items.Find(stack.ItemId) is not ItemDefinition item || Find(position) is not Chest chest)
                {
                    GD.PushWarning($"Chest at {position}: {stack.Count} {stack.ItemId} from the save, lost");
                    continue;
                }
                chest.Add(item, stack.Count);
            }
        }
    }
}
