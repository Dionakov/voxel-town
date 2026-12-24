using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Places several copies of a design in rows, with streets between them, to fill an area between two corners.</summary>
public static class DesignRows
{
    /// <summary>The space between two copies, in blocks.</summary>
    private const int StreetWidth = 2;
    public const int MaxCopies = 30;
    /// <summary>How much higher or lower than the first copy the others can be, in blocks.</summary>
    private const int MaxClimb = 12;

    /// <summary>The ground below the middle of each copy, starting with the one at the first corner.</summary>
    /// <param name="first">The ground at the first corner of the area.</param>
    /// <param name="last">The opposite corner of the area. Its height is ignored.</param>
    /// <param name="size">The size of the design.</param>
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

    /// <summary>The ground at that column. Null if it is too far above or below the first copy.</summary>
    private static Vector3I? FindGround(IBlockSpace blocks, Vector3I near)
    {
        Vector3I? ground = GroundSearch.FindBelow(blocks, near + MaxClimb * Vector3I.Up);
        return ground is Vector3I cell && Math.Abs(cell.Y - near.Y) < MaxClimb ? cell : null;
    }
}
