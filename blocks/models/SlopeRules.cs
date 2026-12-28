using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Finds the shape of steps and roof tiles from the ones around them, so that the corners of a roof are closed.
/// In this class, a side is an index in FacingRules.Fronts.
/// </summary>
public static class SlopeRules
{
    private static readonly int[] Sides = Enumerable.Range(0, FacingRules.Fronts.Length).ToArray();

    /// <summary>
    /// The shapes of the block. There are several where slopes meet in a valley, and they
    /// are all drawn in the same block.
    /// </summary>
    /// <param name="uphill">The side where the block is high if there are no other slopes around it.</param>
    /// <param name="getNeighbor">Returns the block at an offset, at most one block away in each direction.</param>
    public static IReadOnlyList<Slope> Find(int uphill, Func<Vector3I, BlockId> getNeighbor) =>
        FindAmongOthers(getNeighbor) ?? [Slope.Towards([FacingRules.TurnAround(uphill)])];

    /// <summary>The shapes that the slopes around the block give it. Null if they leave it its own direction.</summary>
    /// <param name="getNeighbor">Returns the block at an offset, at most one block away in each direction.</param>
    public static IReadOnlyList<Slope>? FindAmongOthers(Func<Vector3I, BlockId> getNeighbor)
    {
        int[] higher = Sides.Where(side => IsSlope(Front(side) + Vector3I.Up)).ToArray();
        if (higher.Length > 0)
            return higher.Select(side => Slope.Towards([FacingRules.TurnAround(side)])).ToArray();

        foreach (int side in Sides)
        {
            int next = NextSide(side);
            if (IsSlope(Front(side)) && IsSlope(Front(next)) && IsSlope(Front(side) + Front(next) + Vector3I.Up))
                return [Slope.Towards([FacingRules.TurnAround(side), FacingRules.TurnAround(next)])];
        }

        int[] lower = Sides.Where(side => IsSlope(Front(side) + Vector3I.Down)).ToArray();
        if (lower.Length > 0)
            return [Slope.Towards(lower, isHalf: lower.Any(IsRidgeOpposite))];

        return null;

        // Whether another ridge starts on the side opposite to this one. Such a ridge has a slope that goes down beside it.
        bool IsRidgeOpposite(int lowSide)
        {
            Vector3I ahead = -Front(lowSide);
            Vector3I beside = Front(NextSide(lowSide));
            return IsSlope(ahead) && (IsSlope(ahead + beside + Vector3I.Down) || IsSlope(ahead - beside + Vector3I.Down));
        }

        bool IsSlope(Vector3I offset) => BlockRegistry.GetFacing(getNeighbor(offset)) == Facing.Uphill;
    }

    private static Vector3I Front(int side) => FacingRules.Fronts[side];

    private static int NextSide(int side) => (side + 1) % Sides.Length;
}
