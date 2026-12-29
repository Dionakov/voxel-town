using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>
/// Things that are two blocks large, such as a door. Their two blocks are always placed and removed together.
/// The game knows the thing by the position of its first half.
/// </summary>
public static class PairedBlocks
{
    /// <summary>The position of the other block of the pair. Null for a block that isn't part of a pair.</summary>
    public static Vector3I? FindOtherHalf(Vector3I position, BlockType type)
    {
        if (type.OtherHalf.IsEmpty)
            return null;
        return position + (type.IsSecondHalf ? Vector3I.Down : Vector3I.Up);
    }

    /// <summary>The position of the block, and of its other half if it has one.</summary>
    public static IReadOnlyList<Vector3I> ListHalves(Vector3I position, BlockType type) =>
        FindOtherHalf(position, type) is Vector3I otherHalf ? [position, otherHalf] : [position];

    /// <summary>The block type of the other half. Only for a block that is part of a pair.</summary>
    public static BlockType GetOtherType(BlockType type) => BlockRegistry.GetByKey(type.OtherHalf);

    /// <summary>
    /// Places a block, with its other half if it has one. Returns false, and changes nothing, if the block can't be placed.
    /// </summary>
    public static bool Place(IBlockSpace blocks, Vector3I position, BlockType type)
    {
        if (!blocks.SetBlock(position, type.Id))
            return false;
        if (FindOtherHalf(position, type) is Vector3I otherHalf)
        {
            blocks.SetBlock(otherHalf, GetOtherType(type).Id);
        }
        return true;
    }
}
