using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>The geometry of a 1-unit cube's faces, shared by every mesher that draws blocks.</summary>
public static class CubeFaces
{
    public const int Count = 6;

    /// <summary>Indexed by BlockType.Face.</summary>
    public static readonly Vector3I[] Normals = [
        new Vector3I(0, 1, 0), // TOP
        new Vector3I(0, -1, 0), // BOTTOM
        new Vector3I(0, 0, 1), // FRONT
        new Vector3I(0, 0, -1), // BACK
        new Vector3I(-1, 0, 0), // LEFT
        new Vector3I(1, 0, 0), // RIGHT
    ];

    /// <summary>The 4 corners of a face, in the FRONT face's local space, going around the quad.</summary>
    public static readonly Vector3[] Corners = [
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

    /// <summary>[face * 4 + corner]: corner position relative to the block origin.</summary>
    public static List<Vector3> CornerPositions { get; set; } = [];
    /// <summary>[face]: Normals as Vector3.</summary>
    public static List<Vector3> NormalVectors { get; set; } = [];

    static CubeFaces()
    {
        CornerPositions = [];
        NormalVectors = [];
        for (int face = 0; face < Count; face++)
        {
            NormalVectors.Add((Vector3)Normals[face]);
            foreach (Vector3 corner in Corners)
            {
                CornerPositions.Add(ToFaceSpace(corner, (BlockFace)face));
            }
        }
    }

    /// <summary>Moves a point from the FRONT face's local space to the given face, relative to the block origin.</summary>
    public static Vector3 ToFaceSpace(Vector3 localCoords, BlockFace face)
    {
        double x = localCoords.X;
        double y = localCoords.Y;
        double z = localCoords.Z;
        switch (face)
        {
            case BlockFace.Top:
                return new Vector3((float)x, (float)(z + 1), (float)(1 - y));
            case BlockFace.Bottom:
                return new Vector3((float)x, (float)-z, (float)y);
            case BlockFace.Front:
                return new Vector3((float)x, (float)y, (float)(z + 1));
            case BlockFace.Back:
                return new Vector3((float)(1 - x), (float)y, (float)-z);
            case BlockFace.Left:
                return new Vector3((float)-z, (float)y, (float)x);
            case BlockFace.Right:
                return new Vector3((float)(z + 1), (float)y, (float)(1 - x));
        }
        GD.PrintErr("Unknown face ", face);
        return localCoords;
    }
}
