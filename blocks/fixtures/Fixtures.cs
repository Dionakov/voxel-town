using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Remembers where people placed furniture, doors, stations and crops, in the whole world or in
/// one town. Searching the world for a chest block by block would take too long. The terrain
/// generator never creates these blocks.
/// </summary>
public class Fixtures
{
    public event Action<Vector3I, BlockType>? Added;
    public event Action<Vector3I>? Removed;

    private readonly Func<Vector3I, BlockId> _getBlock;
    private readonly Dictionary<Vector3I, BlockType> _types = [];
    private readonly Dictionary<StringName, HashSet<Vector3I>> _positionsByKey = [];

    /// <param name="edits">The player's changes to the world, which contain every fixture already placed.</param>
    public Fixtures(WorldEdits edits, Func<Vector3I, BlockId> getBlock)
    {
        _getBlock = getBlock;
        foreach ((Vector3I chunk, ChunkEdits chunkEdits) in edits.Chunks)
        {
            foreach ((Vector3I local, BlockId block) in chunkEdits.Blocks)
            {
                Add(WorldCoords.ChunkToBlock(chunk) + local, BlockRegistry.GetType(block));
            }
        }
    }

    public IEnumerable<KeyValuePair<Vector3I, BlockType>> All => _types;

    /// <summary>The positions of all the blocks of one type, even in chunks that aren't loaded.</summary>
    public IReadOnlySet<Vector3I> Find(StringName blockKey) =>
        _positionsByKey.TryGetValue(blockKey, out HashSet<Vector3I>? positions) ? positions : ImmutableHashSet<Vector3I>.Empty;

    public void OnBlockChanged(Vector3I position)
    {
        BlockType type = BlockRegistry.GetType(_getBlock(position));
        // A chest that is only turned keeps what is inside.
        if (_types.GetValueOrDefault(position)?.Key == type.Key)
            return;
        Remove(position);
        Add(position, type);
    }

    /// <summary>
    /// Creates a collection with only the fixtures where isInside is true. It is updated when this one changes.
    /// </summary>
    public Fixtures CreatePart(Func<Vector3I, bool> isInside)
    {
        Fixtures part = new(WorldEdits.None, _getBlock);
        foreach ((Vector3I position, BlockType type) in _types)
        {
            AddToPart(position, type);
        }
        Added += AddToPart;
        Removed += part.Remove;
        return part;

        void AddToPart(Vector3I position, BlockType type)
        {
            if (isInside(position))
            {
                part.Add(position, type);
            }
        }
    }

    /// <summary>
    /// Forgets the fixtures where isOutside is true, for example when a new town takes over the
    /// land. The blocks stay in the world.
    /// </summary>
    public void GiveUp(Func<Vector3I, bool> isOutside)
    {
        foreach (Vector3I position in _types.Keys.Where(isOutside).ToList())
        {
            Remove(position);
        }
    }

    private void Remove(Vector3I position)
    {
        if (_types.Remove(position, out BlockType? type))
        {
            _positionsByKey[type.Key].Remove(position);
            Removed?.Invoke(position);
        }
    }

    private void Add(Vector3I position, BlockType type)
    {
        if (!type.IsFixture)
            return;
        _types[position] = type;
        if (!_positionsByKey.TryGetValue(type.Key, out HashSet<Vector3I>? positions))
        {
            positions = [];
            _positionsByKey[type.Key] = positions;
        }
        positions.Add(position);
        Added?.Invoke(position, type);
    }
}
