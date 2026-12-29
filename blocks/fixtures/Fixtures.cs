using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Godot;

namespace VoxelTown;

/// <summary>
/// Remembers where people placed furniture, doors, stations and crops. Searching the world for a chest block by block would take too long. The terrain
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
