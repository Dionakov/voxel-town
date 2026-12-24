using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>How a block made of boxes looks, which depends on what is beside it.</summary>
public static class BlockModel
{
    /// <param name="getNeighbor">The block at that offset, at most one block away in each direction.</param>
    public static IEnumerable<ModelVertex> ListVertices(BlockId block, Func<Vector3I, BlockId> getNeighbor)
    {
        int turns = FacingRules.FindTurns(BlockRegistry.GetFacing(block), getNeighbor);
        IEnumerable<ModelVertex> sides = Enumerable.Range(0, FacingRules.Fronts.Length)
            .SelectMany(side => BlockRegistry.GetModel(block, side, FindPart(block, getNeighbor(FacingRules.Fronts[side]))));
        return BlockRegistry.GetModel(block, turns).Concat(sides);
    }

    private static ModelPart FindPart(BlockId block, BlockId neighbor) => Joins(block, neighbor) ? ModelPart.JoinedSide : ModelPart.OpenSide;

    private static bool Joins(BlockId block, BlockId neighbor) =>
        neighbor == block || (BlockRegistry.JoinsWalls(block) && (BlockRegistry.JoinsWalls(neighbor) || BlockRegistry.IsOpaque(neighbor)));
}
