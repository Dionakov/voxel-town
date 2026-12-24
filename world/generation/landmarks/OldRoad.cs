using System;
using Godot;

namespace VoxelTown;

/// <summary>An old road between two landmarks. It starts and ends just outside them.</summary>
public class OldRoad
{
    public const double HalfWidth = 1.7;
    /// <summary>
    /// The largest distance between the road and a straight line, in blocks. The next
    /// number is the length of one bend.
    /// </summary>
    public const double Bend = 14.0;
    private const double BendLength = 90.0;

    public double Length { get; }

    private readonly Vector2 _start;
    private readonly Vector2 _direction;
    private readonly double _bendSide;
    private readonly double _startGap;
    private readonly double _endGap;

    public OldRoad(LandmarkPlan from, LandmarkPlan to)
    {
        _start = from.Column;
        Vector2 offset = to.Column - _start;
        Length = offset.Length();
        _direction = offset / (float)Length;
        _bendSide = ((uint)GD.Hash(from.Column) & 1) != 0 ? 1.0 : -1.0;
        _startGap = from.Landmark.Reach;
        _endGap = to.Landmark.Reach;
    }

    /// <summary>
    /// The distance from a block to the middle of the road. It treats the road as if it
    /// continued forever past its ends.
    /// </summary>
    public double GetDistanceFromMiddle(Vector2I block)
    {
        Vector2 offset = block - _start;
        double along = offset.Dot(_direction);
        if (along < _startGap || along > Length - _endGap)
            return double.PositiveInfinity;
        // Both ends stay in place: the bend grows from 0 and shrinks back to 0.
        double bend = Mathf.Sin(along / BendLength * Math.Tau) * _bendSide * Bend * Mathf.Sin(along / Length * Math.PI);
        return Mathf.Abs(offset.Cross(_direction) - bend);
    }

    public bool Covers(Vector2I block) => GetDistanceFromMiddle(block) < HalfWidth;

    /// <summary>Whether the point is within the distance of the road. It treats the road as a straight line.</summary>
    public bool IsNear(Vector2 point, double distance) =>
        Geometry2D.GetClosestPointToSegment(point, _start, _start + _direction * (float)Length).DistanceTo(point) < distance;
}
