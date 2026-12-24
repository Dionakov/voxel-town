using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// The shape of a block of steps or roof tiles. It is made of treads: flat boxes on top of each other, each a
/// little shorter than the one below.
/// </summary>
/// <param name="LowSides">The sides where the shape goes down, one bit for each index of FacingRules.Fronts. One side gives a plain slope, two give a corner or a ridge, and four give a peak.</param>
/// <param name="IsHalf">Whether only the lower half is there. This is used where two ridges meet.</param>
public readonly record struct Slope(int LowSides, bool IsHalf = false)
{
    /// <summary>The number of different shapes. Index is always below it.</summary>
    public const int Count = 32;
    /// <summary>A box that is thinner than this after the cutting is left out. In sixteenths of a block.</summary>
    private const float MinSize = 2.0f;

    public int Index => LowSides + (IsHalf ? Count / 2 : 0);

    public static Slope FromIndex(int index) => new(index % (Count / 2), index >= Count / 2);

    public static Slope Towards(IEnumerable<int> lowSides, bool isHalf = false) => new(lowSides.Aggregate(0, (bits, side) => bits | (1 << side)), isHalf);

    /// <param name="treads">The treads of a plain slope that goes up towards -z.</param>
    public IEnumerable<BoxShape> Shape(IEnumerable<BoxShape> treads)
    {
        int[] lowSides = ListLowSides().ToArray();
        bool isHalf = IsHalf;
        return treads
            .Where(tread => !isHalf || tread.From.Y < ModelBox.UnitsPerBlock / 2.0f)
            .Select(tread => lowSides.Aggregate(Uncut(tread), (box, side) => box.CutLike(tread.Turn(FacingRules.TurnAround(side)), FacingRules.Fronts[side])))
            .Where(tread => Math.Min(tread.Size.X, tread.Size.Z) > MinSize);
    }

    private static BoxShape Uncut(BoxShape tread) =>
        tread with { From = tread.From * Vector3.Up, To = tread.To with { X = ModelBox.UnitsPerBlock, Z = ModelBox.UnitsPerBlock } };

    private IEnumerable<int> ListLowSides()
    {
        int lowSides = LowSides;
        return Enumerable.Range(0, FacingRules.Fronts.Length).Where(side => (lowSides & (1 << side)) != 0);
    }
}
