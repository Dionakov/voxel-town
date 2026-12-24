using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>The shape of steps or roof tiles, which are made of treads: one box above the other, each a little shorter.</summary>
/// <param name="LowSides">One bit for each of FacingRules.Fronts. One low side is a plain slope, two are a corner or a ridge, four are a peak.</param>
/// <param name="IsHalf">Only the lower treads: where ridges meet.</param>
public readonly record struct Slope(int LowSides, bool IsHalf = false)
{
    /// <summary>Every index is below this.</summary>
    public const int Count = 32;
    /// <summary>Thinner boxes are left out, in sixteenths of a block.</summary>
    private const float MinSize = 2.0f;

    public int Index => LowSides + (IsHalf ? Count / 2 : 0);

    public static Slope FromIndex(int index) => new(index % (Count / 2), index >= Count / 2);

    public static Slope Towards(IEnumerable<int> lowSides, bool isHalf = false) => new(lowSides.Aggregate(0, (bits, side) => bits | (1 << side)), isHalf);

    /// <param name="treads">Of a plain slope, high towards -z.</param>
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
