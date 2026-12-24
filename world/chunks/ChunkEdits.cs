using System.Collections.Generic;
using System.Collections.Immutable;
using Godot;

namespace VoxelTown;

/// <summary>The player's changes in one chunk, by local position. The object never changes: With() returns a new one.</summary>
public sealed class ChunkEdits
{
    public static readonly ChunkEdits None = new(ImmutableDictionary<Vector3I, BlockId>.Empty);

    private readonly ImmutableDictionary<Vector3I, BlockId> _blocks;

    private ChunkEdits(ImmutableDictionary<Vector3I, BlockId> blocks)
    {
        _blocks = blocks;
    }

    public static ChunkEdits From(IEnumerable<KeyValuePair<Vector3I, BlockId>> blocks) => new(blocks.ToImmutableDictionary());

    public IReadOnlyDictionary<Vector3I, BlockId> Blocks => _blocks;

    /// <summary>Putting back the generated block still counts as an edit (harmless).</summary>
    public ChunkEdits With(Vector3I localPosition, BlockId blockId) => new(_blocks.SetItem(localPosition, blockId));
}
