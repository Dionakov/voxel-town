using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>
/// Things that are two blocks large, such as a door, a bed or a carpentry bench. Their two blocks are always placed and removed together.
/// Other code refers to the pair by the position of its first half only: the foot of a bed, the lower half of a door,
/// the left half of a carpentry bench.
/// </summary>
public static class PairedBlocks
{
    /// <summary>
    /// The position of the other block of the pair. Null for a block that isn't part of a pair.
    /// </summary>
    public static Vector3I? FindOtherHalf(Vector3I position, BlockType type)
    {
        if (type.OtherHalf.IsEmpty)
            return null;
        Vector3I toSecond = FindSecondHalf(type);
        return type.IsSecondHalf ? position - toSecond : position + toSecond;
    }

    /// <summary>
    /// The direction from the first half to the second one. A door stands up. A workstation shows its long side to the player, so
    /// its second half is at its side. The pillow of a bed is in front of the foot.
    /// </summary>
    private static Vector3I FindSecondHalf(BlockType type) => type.Facing switch
    {
        Facing.Static => Vector3I.Up,
        Facing.ToPlayer => FacingRules.Fronts[FacingRules.TurnRight(type.Turns)],
        _ => FacingRules.Fronts[type.Turns],
    };

    /// <summary>
    /// The position of the first half of the pair, whichever half is given. A block that isn't part of a pair gives its own position.
    /// </summary>
    public static Vector3I FindFirstHalf(Vector3I position, BlockType type) =>
        type.IsSecondHalf ? FindOtherHalf(position, type)!.Value : position;

    /// <summary>The position of the block, and of its other half if it has one.</summary>
    public static IReadOnlyList<Vector3I> ListHalves(Vector3I position, BlockType type) =>
        FindOtherHalf(position, type) is Vector3I otherHalf ? [position, otherHalf] : [position];

    /// <summary>The block type of the other half. Only for a block that is part of a pair.</summary>
    public static BlockType GetOtherType(BlockType type) => BlockRegistry.GetTurned(BlockRegistry.GetByKey(type.OtherHalf), type.Turns);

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
