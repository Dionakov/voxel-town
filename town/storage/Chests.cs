using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>All the chests of a town. Their contents together are the town's stock.</summary>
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

    /// <summary>Null if there is no chest at that position.</summary>
    public Chest? Find(Vector3I position) => _chests.GetValueOrDefault(position);

    /// <summary>How many of an item all the chests hold together.</summary>
    public int CountOf(ItemDefinition item) => _chests.Values.Sum(chest => chest.CountOf(item));

    /// <summary>Adds items to any chests that have room. Returns how many fit.</summary>
    public int Add(ItemDefinition item, int count)
    {
        int added = 0;
        foreach (Chest chest in _chests.Values)
        {
            added += count - added - chest.Add(item, count - added);
        }
        return added;
    }

    /// <summary>
    /// Moves a load into any chests that have room. What doesn't fit stays in the load.
    /// Returns how many items were moved.
    /// </summary>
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

    /// <summary>
    /// Takes items from any chests. Returns how many were taken: count, or fewer if the chests didn't have that many.
    /// </summary>
    public int Take(ItemDefinition item, int count)
    {
        int taken = 0;
        foreach (Chest chest in _chests.Values)
        {
            taken += chest.Take(item, count - taken);
        }
        return taken;
    }

    /// <summary>The nearest chest that meets the condition. Null if there is none.</summary>
    public Vector3I? FindNearest(Vector3I from, Func<Vector3I, Chest, bool> willDo) => _chests
        .Where(entry => willDo(entry.Key, entry.Value))
        .OrderBy(entry => (entry.Key - from).LengthSquared())
        .Select(entry => (Vector3I?)entry.Key)
        .FirstOrDefault();

    public ChestsState GetState() => new(_chests.ToDictionary(
        entry => entry.Key,
        entry => (IReadOnlyList<SavedStack>)entry.Value.Counts.Select(content => new SavedStack(content.Key.Id, content.Value)).ToList()));

    /// <summary>
    /// Restores the contents of the chests. The chest blocks themselves are restored with the
    /// player's changes to the world.
    /// </summary>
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
