using System;
using Godot;

namespace VoxelTown;

public static class PlaceRules
{
    /// <summary>
    /// Where a new block goes: beside the aimed face, or in place of the aimed block if it is a plant or if the
    /// new block replaces the ground.
    /// </summary>
    public static Vector3I ChoosePosition(BlockType block, VoxelRaycast.Hit aimed, Func<Vector3I, BlockId> getBlock)
    {
        bool isPlantAimed = GetType(aimed.Position).IsReplaceable;
        Vector3I ground = isPlantAimed ? aimed.Position + Vector3I.Down : aimed.Position;
        if (block.ReplacesGround && GetType(ground).Ground != GroundKind.None)
            return ground;
        return isPlantAimed ? aimed.Position : aimed.GetNeighborPosition();

        BlockType GetType(Vector3I cell) => BlockRegistry.GetType(getBlock(cell));
    }

    public static bool CanStandThere(BlockType block, Vector3I position, Func<Vector3I, BlockId> getBlock)
    {
        if (block.NeedsFarmland && !GetType(position + Vector3I.Down).IsFarmland)
            return false;
        if (block.NeedsSoil && GetType(position + Vector3I.Down).Ground != GroundKind.Soil)
            return false;
        return PairedBlocks.FindOtherHalf(position, block) is not Vector3I otherHalf
            || GetType(otherHalf).Id == BlockId.Air
            || GetType(otherHalf).IsReplaceable;

        BlockType GetType(Vector3I cell) => BlockRegistry.GetType(getBlock(cell));
    }
}
