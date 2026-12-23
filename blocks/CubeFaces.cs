using System;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>The geometry of a 1-unit cube's faces, shared by every mesher that draws blocks.</summary>
public static class CubeFaces
{
    public const int Count = 6;

    /// <summary>Indexed by BlockFace.</summary>
    public static readonly Vector3I[] Normals = [
        Vector3I.Up,
        Vector3I.Down,
        Vector3I.Back,
        Vector3I.Forward,
        Vector3I.Left,
        Vector3I.Right,
    ];

    /// <summary>The 4 corners of a face, in the front face's local space, going around the quad.</summary>
    private static readonly Vector3[] Corners = [
        new Vector3(0, 0, 0),
        new Vector3(0, 1, 0),
        new Vector3(1, 1, 0),
        new Vector3(1, 0, 0),
    ];

    public static readonly Vector2[] CornerUvs = [
        new Vector2(0, 1),
        new Vector2(0, 0),
        new Vector2(1, 0),
        new Vector2(1, 1),
    ];

    /// <summary>
    /// The 2 triangles of a quad, as corner indices (same winding for both).
    /// Cut along corner 0 - corner 2:
    /// </summary>
    public static readonly int[] TrianglesDiagonal02 = [0, 1, 2, 0, 2, 3];
    /// <summary>Cut along corner 1 - corner 3 (the "flipped" quad):</summary>
    public static readonly int[] TrianglesDiagonal13 = [1, 2, 3, 0, 1, 3];

    /// <summary>[face][corner]: corner position relative to the block origin.</summary>
    public static readonly Vector3[][] CornerPositions = Enum.GetValues<BlockFace>()
        .Select(face => Corners.Select(corner => ToFaceSpace(corner, face)).ToArray())
        .ToArray();

    /// <summary>[face]: Normals as Vector3.</summary>
    public static readonly Vector3[] NormalVectors = Normals.Select(normal => (Vector3)normal).ToArray();

    /// <summary>Moves a point from the front face's local space to the given face, relative to the block origin.</summary>
    private static Vector3 ToFaceSpace(Vector3 point, BlockFace face) => face switch
    {
        BlockFace.Top => new Vector3(point.X, point.Z + 1, 1 - point.Y),
        BlockFace.Bottom => new Vector3(point.X, -point.Z, point.Y),
        BlockFace.Front => new Vector3(point.X, point.Y, point.Z + 1),
        BlockFace.Back => new Vector3(1 - point.X, point.Y, -point.Z),
        BlockFace.Left => new Vector3(-point.Z, point.Y, point.X),
        BlockFace.Right => new Vector3(point.Z + 1, point.Y, 1 - point.X),
        _ => throw new ArgumentOutOfRangeException(nameof(face), face, null),
    };
}
