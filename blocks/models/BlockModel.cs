using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Chooses the model of a block made of boxes, which depends on the blocks beside it.</summary>
public static class BlockModel
{
    /// <summary>
    /// Raises one of the two slopes that overlap in a valley. Without it, their treads
    /// have the same height and flicker.
    /// </summary>
    private static readonly Vector3 ValleyLift = 0.002f * Vector3.Up;

    /// <param name="getNeighbor">Returns the block at an offset, at most one block away in each direction.</param>
    public static IEnumerable<ModelVertex> ListVertices(BlockId block, Func<Vector3I, BlockId> getNeighbor)
    {
        if (BlockRegistry.GetFacing(block) == Facing.Uphill)
            return ListSlopeVertices(block, SlopeRules.Find(getNeighbor));
        int turns = FacingRules.FindTurns(BlockRegistry.GetFacing(block), getNeighbor);
        IEnumerable<ModelVertex> sides = Enumerable.Range(0, FacingRules.Fronts.Length)
            .SelectMany(side => BlockRegistry.GetModel(block, side, FindPart(block, getNeighbor(FacingRules.Fronts[side]))));
        return BlockRegistry.GetModel(block, turns).Concat(sides);
    }

    private static IEnumerable<ModelVertex> ListSlopeVertices(BlockId block, IReadOnlyList<Slope> slopes) =>
        from index in Enumerable.Range(0, slopes.Count)
        from vertex in BlockRegistry.GetSlope(block, slopes[index])
        select vertex with { Position = vertex.Position + index * ValleyLift };

    private static ModelPart FindPart(BlockId block, BlockId neighbor) => Joins(block, neighbor) ? ModelPart.JoinedSide : ModelPart.OpenSide;

    private static bool Joins(BlockId block, BlockId neighbor) =>
        neighbor == block || (BlockRegistry.JoinsWalls(block) && (BlockRegistry.JoinsWalls(neighbor) || BlockRegistry.IsOpaque(neighbor)));
}
