using Godot;

namespace VoxelTown;

/// <summary>Things two blocks tall, such as a door: a lower and an upper block that come and go together.</summary>
public static class PairedBlocks
{
    /// <summary>Null for a block that stands alone.</summary>
    public static Vector3I? FindOtherHalf(Vector3I position, BlockType type)
    {
        if (type.OtherHalf.IsEmpty)
            return null;
        return position + (type.IsUpperHalf ? Vector3I.Down : Vector3I.Up);
    }
}
