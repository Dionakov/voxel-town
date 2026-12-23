using System.Collections.Generic;
using System.Linq;
using System;
using Godot;

namespace VoxelTown;

/// <summary>Block faces with ambient occlusion. UV2: x = texture layer, y = AO level (0..3).</summary>
public class CubeEmitter : SurfaceEmitter
{
    /// <summary>
    /// Debug (chunk lab): false = always split quads along the same diagonal.
    /// Static, so the lab can flip it without threading a parameter through Chunk and the jobs.
    /// </summary>
    public static bool QuadFlipEnabled { get; set; } = true;

    /// <summary>What every face of a kind shares, 6 vertices at once: appending whole arrays is much faster.</summary>
    private static readonly List<Vector3[]> _normalsByFace = [];
    private static Vector2[] _uvsDiagonal02 = [];
    private static Vector2[] _uvsDiagonal13 = [];

    private byte[] _blocks = [];
    private byte[] _opaque = [];
    private readonly int[] _aoLevels = [0, 0, 0, 0];

    static CubeEmitter()
    {
        for (int face = 0; face < CubeFaces.Count; face++)
        {
            Vector3[] faceNormals = new Vector3[6];
            Array.Fill(faceNormals, CubeFaces.NormalVectors[face]);
            _normalsByFace.Add(faceNormals);
        }
        _uvsDiagonal02 = GetCornerUvs(CubeFaces.TrianglesDiagonal02);
        _uvsDiagonal13 = GetCornerUvs(CubeFaces.TrianglesDiagonal13);
    }

    private static Vector2[] GetCornerUvs(int[] triangles)
    {
        List<Vector2> uvs = [];
        foreach (int corner in triangles)
        {
            uvs.Add(CubeFaces.CornerUvs[corner]);
        }
        return uvs.ToArray();
    }

    public CubeEmitter(byte[] blocks)
    {
        _blocks = blocks;
        _opaque = BlockRegistry.GetOpaqueTable();
    }

    /// <summary>blockOrigin: local position of the block, index: its index in ChunkData.blocks.</summary>
    public void AddFace(Vector3 blockOrigin, int index, int face, int layer)
    {
        FaceAo.Compute(_aoLevels, _blocks, _opaque, index, face);

        // Cut along the diagonal whose corners look most alike, so a dark corner doesn't bleed
        // along the diagonal.
        int[] triangles = CubeFaces.TrianglesDiagonal02;
        Vector2[] uvs = _uvsDiagonal02;
        if (QuadFlipEnabled && _aoLevels[1] + _aoLevels[3] > _aoLevels[0] + _aoLevels[2])
        {
            triangles = CubeFaces.TrianglesDiagonal13;
            uvs = _uvsDiagonal13;
        }

        int cornerStart = face * 4;
        foreach (int corner in triangles)
        {
            _vertices.Add(blockOrigin + CubeFaces.CornerPositions[cornerStart + corner]);
            _uvs2.Add(new Vector2(layer, _aoLevels[corner]));
        }
        _normals.AddRange(_normalsByFace[face]);
        _uvs.AddRange(uvs);
    }
}
