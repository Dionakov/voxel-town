using Godot;

namespace VoxelTown;

/// <summary>
/// Things that are two blocks tall, such as a door. Their lower and upper blocks are
/// always placed and removed together.
/// </summary>
public static class PairedBlocks
{
    /// <summary>The position of the other block of the pair. Null for a block that isn't part of a pair.</summary>
    public static Vector3I? FindOtherHalf(Vector3I position, BlockType type)
    {
        if (type.OtherHalf.IsEmpty)
            return null;
        return position + (type.IsUpperHalf ? Vector3I.Down : Vector3I.Up);
    }
}
