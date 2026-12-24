using System;
using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>How a block made of boxes looks, which depends on what is beside it.</summary>
public static class BlockModel
{
    /// <param name="getNeighbor">The block at that offset, at most one block away in each direction.</param>
    public static IEnumerable<ModelVertex> ListVertices(BlockId block, Func<Vector3I, BlockId> getNeighbor) =>
        BlockRegistry.GetModel(block, FacingRules.FindTurns(BlockRegistry.GetFacing(block), getNeighbor));
}
