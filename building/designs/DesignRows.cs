using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Copies of a design side by side, with streets between them, from one corner of an area to the other.</summary>
public static class DesignRows
{
    /// <summary>In blocks.</summary>
    public const int StreetWidth = 2;
    public const int MaxCopies = 30;
    /// <summary>In blocks above or below the first copy.</summary>
    private const int MaxClimb = 12;

    /// <summary>The ground under the middle of each copy, starting with the first corner.</summary>
    /// <param name="first">The ground there.</param>
    /// <param name="last">The height doesn't matter.</param>
    /// <param name="size">Of the design.</param>
    public static IReadOnlyList<Vector3I> ListGrounds(IBlockSpace blocks, Vector3I first, Vector3I last, Vector3I size)
    {
        Vector3I step = size + StreetWidth * Vector3I.One;
        Vector3I offset = last - first;
        int countX = Math.Min(Math.Abs(offset.X) / step.X + 1, MaxCopies);
        int countZ = Math.Min(Math.Abs(offset.Z) / step.Z + 1, MaxCopies / countX);
        IEnumerable<Vector3I> others =
            (from z in Enumerable.Range(0, countZ)
             from x in Enumerable.Range(0, countX)
             select first + new Vector3I(x * step.X * Math.Sign(offset.X), 0, z * step.Z * Math.Sign(offset.Z)))
            .Skip(1);
        return [first, .. others.Select(place => FindGround(blocks, place)).OfType<Vector3I>()];
    }

    /// <summary>Null on a cliff, or in a hole.</summary>
    private static Vector3I? FindGround(IBlockSpace blocks, Vector3I near)
    {
        Vector3I? ground = GroundSearch.FindBelow(blocks, near + MaxClimb * Vector3I.Up);
        return ground is Vector3I cell && Math.Abs(cell.Y - near.Y) < MaxClimb ? cell : null;
    }
}
