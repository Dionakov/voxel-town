using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// All the player's changes: the difference between the world and what the terrain generator makes. Only the
/// chunk that owns a block records its edit, and the copies in the neighbors' padding are derived from it. The
/// object never changes: With() returns a new one. A chunk job can therefore keep reading the edits it was given
/// while the player continues to build.
/// </summary>
public sealed class WorldEdits
{
    public static readonly WorldEdits None = new(ImmutableDictionary<Vector3I, ChunkEdits>.Empty);

    private static readonly int[] AroundZero = [-1, 0, 1];
    /// <summary>The chunk itself and the 26 that touch it.</summary>
    private static readonly Vector3I[] OffsetsAround =
        (from x in AroundZero from y in AroundZero from z in AroundZero select new Vector3I(x, y, z)).ToArray();

    private readonly ImmutableDictionary<Vector3I, ChunkEdits> _chunks;

    private WorldEdits(ImmutableDictionary<Vector3I, ChunkEdits> chunks)
    {
        _chunks = chunks;
    }

    public static WorldEdits From(IEnumerable<KeyValuePair<Vector3I, ChunkEdits>> chunks) => new(chunks.ToImmutableDictionary());

    /// <summary>The edits of each chunk, by chunk position.</summary>
    public IReadOnlyDictionary<Vector3I, ChunkEdits> Chunks => _chunks;

    public bool Contains(Vector3I blockPosition) =>
        _chunks.TryGetValue(WorldCoords.BlockToChunk(blockPosition), out ChunkEdits? edits) && edits.Blocks.ContainsKey(WorldCoords.BlockToLocal(blockPosition));

    public WorldEdits With(Vector3I chunkPosition, Vector3I localPosition, BlockId blockId) =>
        new(_chunks.SetItem(chunkPosition, _chunks.GetValueOrDefault(chunkPosition, ChunkEdits.None).With(localPosition, blockId)));

    /// <summary>
    /// Applies the edits of the chunk, and those of its neighbors that are in its padding. Returns the same data if
    /// there are none, or else an edited copy.
    /// </summary>
    public ChunkData ApplyTo(ChunkData data, Vector3I chunkPosition)
    {
        if (_chunks.IsEmpty)
            return data;
        ChunkData? edited = null;
        foreach (Vector3I offset in OffsetsAround)
        {
            if (!_chunks.TryGetValue(chunkPosition + offset, out ChunkEdits? chunkEdits))
                continue;
            edited ??= data.Duplicate();
            foreach ((Vector3I neighborPosition, BlockId blockId) in chunkEdits.Blocks)
            {
                // The neighbor's local x = 15 is this chunk's x = -1.
                Vector3I localPosition = neighborPosition + offset * ChunkData.ChunkSize;
                if (ChunkData.AreCoordsOutOfBounds(localPosition))
                    continue;
                // Nodes are permanent: an old edit where a node now stands is dropped.
                if (BlockRegistry.IsNodePart(edited.GetBlock(localPosition)))
                    continue;
                edited.SetBlock(localPosition, blockId);
            }
        }
        return edited ?? data;
    }
}
