using System;
using Godot;

namespace VoxelTown;

public static class PlaceRules
{
    /// <summary>Where a new block goes: against the aimed face, or in place of a plant.</summary>
    public static Vector3I ChoosePosition(VoxelRaycast.Hit aimed, Func<Vector3I, BlockId> getBlock)
    {
        bool isReplaceable = BlockRegistry.GetType(getBlock(aimed.Position)).IsReplaceable;
        return isReplaceable ? aimed.Position : aimed.GetNeighborPosition();
    }

    public static bool CanStandThere(BlockType block, Vector3I position, Func<Vector3I, BlockId> getBlock) =>
        !block.NeedsSoil || BlockRegistry.GetType(getBlock(position + Vector3I.Down)).Ground == GroundKind.Soil;
}
