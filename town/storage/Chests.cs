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

    /// <summary>Adds items to any chests that accept them and have room. Returns how many fit.</summary>
    public int Add(ItemDefinition item, int count)
    {
        int added = 0;
        foreach (Chest chest in _chests.Values.Where(chest => chest.Accepts(item)))
        {
            added += count - added - chest.Add(item, count - added);
        }
        return added;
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

    public ChestsState GetState() => new(
        _chests.ToDictionary(
            entry => entry.Key,
            entry => (IReadOnlyList<SavedStack>)entry.Value.Counts.Select(content => new SavedStack(content.Key.Id, content.Value)).ToList()),
        _chests.Where(entry => entry.Value.AcceptedKinds.Count > 0).ToDictionary(
            entry => entry.Key,
            entry => (IReadOnlyList<string>)entry.Value.AcceptedKinds.Select(item => item.Id.ToString()).ToList()));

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
        foreach ((Vector3I position, IReadOnlyList<string> itemIds) in state.AcceptedKinds)
        {
            if (Find(position) is Chest chest)
            {
                chest.AcceptedKinds = itemIds.Select(itemId => _items.Find(itemId)).OfType<ItemDefinition>().ToList();
            }
        }
    }
}
