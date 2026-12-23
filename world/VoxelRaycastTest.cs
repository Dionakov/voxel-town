using System.Collections.Generic;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public partial class VoxelRaycastTest
{
    public const double MaxDistance = 5.0;
    public const double Epsilon = 0.0001;

    public static IEnumerable<object[]> HitsTheFaceItEntersCases =>
    [
        [new Vector3(2.25f, 1.5f, 0.5f), new Vector3(0.8f, 0.6f, 0), new Vector3I(4, 2, 0), new Vector3I(-1, 0, 0)], // XY diagonal, side face
        [new Vector3(2.25f, 1.5f, 0.5f), new Vector3(0.8f, 0.6f, 0), new Vector3I(4, 3, 0), new Vector3I(0, -1, 0)], // XY diagonal, bottom face
        [new Vector3(0.5f, 5.5f, 0.5f), new Vector3(0, -1, 0), new Vector3I(0, 2, 0), new Vector3I(0, 1, 0)], // straight down
        [new Vector3(-0.5f, 0.5f, 0.5f), new Vector3(-1, 0, 0), new Vector3I(-3, 0, 0), new Vector3I(1, 0, 0)], // -X from a negative start
        [new Vector3(0.5f, 0.5f, 0.5f), new Vector3(0, 0, 1), new Vector3I(0, 0, 3), new Vector3I(0, 0, -1)], // +Z
        [new Vector3(0.5f, 0.5f, 0.5f), new Vector3(0, 0, -1), new Vector3I(0, 0, -3), new Vector3I(0, 0, 1)], // -Z
        [new Vector3(-0.9f, 0.5f, 0.5f), new Vector3(1, 0, 0), new Vector3I(4, 0, 0), new Vector3I(-1, 0, 0)], // just inside reach (4.9 m)
        [new Vector3(0.5f, 0.5f, 2.0f), new Vector3(1, 0, 0), new Vector3I(2, 0, 2), new Vector3I(-1, 0, 0)], // integer start on a still axis
        [new Vector3(0.5f, 3.5f, 0.5f), new Vector3(-0.3f, -0.8f, 0.5f), new Vector3I(-1, -1, 2), new Vector3I(0, 1, 0)], // 3-axis diagonal, top face
        // Off-centre starts: the + and - walls are at different distances.
        [new Vector3(0.2f, 1.6f, 0.7f), new Vector3(-1, -0.2f, 0), new Vector3I(-3, 1, 0), new Vector3I(1, 0, 0)],
        [new Vector3(0.2f, 3.9f, 0.7f), new Vector3(-0.3f, -0.8f, 0.5f), new Vector3I(-1, 1, 1), new Vector3I(0, 1, 0)],
        [new Vector3(0.9f, 1.6f, 0.1f), new Vector3(0.6f, -0.5f, -0.6f), new Vector3I(1, 0, -1), new Vector3I(0, 1, 0)],
    ];

    [TestCase]
    [DataPoint(nameof(HitsTheFaceItEntersCases))]
    public void HitsTheFaceItEnters(Vector3 start, Vector3 direction, Vector3I block, Vector3I normal)
    {
        VoxelRaycast.Hit hit = RaycastTo(start, direction, block);
        AssertThat(hit.NoHit).AppendFailureMessage("expected a hit").IsFalse();
        AssertThat(hit.Position).IsEqual(block);
        AssertThat(hit.Normal).IsEqual(normal);
        AssertThat(hit.Distance).IsEqualApprox(DistanceToFace(start, direction, block, normal), Epsilon);
    }

    public static IEnumerable<object[]> MissesCases =>
    [
        [new Vector3(0.5f, 0.5f, 0.5f), new Vector3(1, 0, 0), new Vector3I(9, 0, 0)], // +X beyond reach
        [new Vector3(0.5f, 0.5f, 0.5f), new Vector3(-1, 0, 0), new Vector3I(-9, 0, 0)], // -X beyond reach (8.5 m)
        [new Vector3(0.5f, 0.5f, 0.5f), Vector3.Zero, new Vector3I(1, 0, 0)], // zero direction
    ];

    [TestCase]
    [DataPoint(nameof(MissesCases))]
    public void Misses(Vector3 start, Vector3 direction, Vector3I block)
    {
        AssertThat(RaycastTo(start, direction, block).NoHit).IsTrue();
    }

    /// <summary>Checks the oracle itself against distances worked out by hand.</summary>
    [TestCase]
    public void DistanceToFaceOracle()
    {
        AssertThat(DistanceToFace(new Vector3(0.5f, 5.5f, 0.5f), new Vector3(0, -1, 0), new Vector3I(0, 2, 0), new Vector3I(0, 1, 0))).IsEqualApprox(2.5, Epsilon);
        AssertThat(DistanceToFace(new Vector3(-0.5f, 0.5f, 0.5f), new Vector3(-1, 0, 0), new Vector3I(-3, 0, 0), new Vector3I(1, 0, 0))).IsEqualApprox(1.5, Epsilon);
        AssertThat(DistanceToFace(new Vector3(-0.9f, 0.5f, 0.5f), new Vector3(1, 0, 0), new Vector3I(4, 0, 0), new Vector3I(-1, 0, 0))).IsEqualApprox(4.9, Epsilon);
    }

    private VoxelRaycast.Hit RaycastTo(Vector3 start, Vector3 direction, Vector3I block)
    {
        return VoxelRaycast.Raycast(start, direction, MaxDistance,
            position => position == block);
    }

    /// <summary>
    /// Distance along the ray from start to the face of block that normal points out of.
    /// Independent of the DDA: it intersects the ray with that face's plane directly.
    /// </summary>
    private double DistanceToFace(Vector3 start, Vector3 direction, Vector3I block, Vector3I normal)
    {
        int axis = (int)normal.Abs().MaxAxisIndex();
        // A block spans [block, block + 1] on each axis: +normal is its far side, -normal its near side
        double faceCoordinate = block[axis] + (normal[axis] > 0 ? 1 : 0);
        return (faceCoordinate - start[axis]) / direction.Normalized()[axis];
    }
}
