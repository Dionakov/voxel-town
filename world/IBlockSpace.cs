using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>
/// Blocks that the game rules can read and change. In the game it is the world, and
/// in tests a small set of blocks.
/// </summary>
public interface IBlockSpace
{
    /// <summary>Returns air where no chunk is loaded.</summary>
    BlockId GetBlock(Vector3I blockPosition);

    /// <summary>
    /// Changes a block. Returns false, and changes nothing, if the block can't be changed, for example
    /// because its chunk isn't loaded.
    /// </summary>
    bool SetBlock(Vector3I blockPosition, BlockId blockId);

    /// <summary>Removes a block. Leaves air, or water if there is water beside it. Returns false like SetBlock().</summary>
    bool RemoveBlock(Vector3I blockPosition);

    bool IsLoaded(Vector3I blockPosition);

    /// <summary>
    /// Whether the block was changed since the terrain was generated, by the player, a villager or a plant that grew.
    /// </summary>
    bool IsEdited(Vector3I blockPosition);

    /// <summary>The positions of all the blocks of the wanted types in one chunk. Empty if the chunk isn't loaded.</summary>
    IReadOnlyList<Vector3I> ListBlocks(Vector3I chunkPosition, IReadOnlySet<BlockId> wanted);
}
