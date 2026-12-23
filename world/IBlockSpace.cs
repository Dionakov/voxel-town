using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>The blocks of a world, for rules that read and change them. Tests use a small one of their own.</summary>
public interface IBlockSpace
{
    /// <summary>Returns air where nothing is loaded.</summary>
    BlockId GetBlock(Vector3I blockPosition);

    /// <summary>Returns false, and changes nothing, where blocks can't change.</summary>
    bool SetBlock(Vector3I blockPosition, BlockId blockId);

    /// <summary>Leaves whatever fills the empty space. Returns false like SetBlock().</summary>
    bool RemoveBlock(Vector3I blockPosition);

    bool IsLoaded(Vector3I blockPosition);

    /// <summary>Somebody dug or built there, or something grew: it isn't what the terrain generator made.</summary>
    bool IsEdited(Vector3I blockPosition);

    /// <summary>The positions of some kinds of blocks in one chunk. None if it isn't loaded.</summary>
    IReadOnlyList<Vector3I> ListBlocks(Vector3I chunkPosition, IReadOnlySet<BlockId> wanted);
}
