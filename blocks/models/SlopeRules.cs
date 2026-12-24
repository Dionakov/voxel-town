using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Finds the shape of steps and roof tiles from the ones around them, so that a roof laid row by row closes
/// at its corners. "Sides" are indexes in FacingRules.Fronts.
/// </summary>
public static class SlopeRules
{
    private static readonly int[] Sides = Enumerable.Range(0, FacingRules.Fronts.Length).ToArray();

    /// <summary>More than one where slopes meet in a valley: the block is all of them at once.</summary>
    /// <param name="getNeighbor">The block at that offset, at most one block away in each direction.</param>
    public static IReadOnlyList<Slope> Find(Func<Vector3I, BlockId> getNeighbor)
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

        return [Slope.Towards([FacingRules.TurnAround(FacingRules.FindTurns(Facing.Uphill, getNeighbor))])];

        // Another ridge starts there, with a slope down on one of its sides.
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
