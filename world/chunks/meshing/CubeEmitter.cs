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

    private byte[] _blocks = [];
    private byte[] _opaque = [];
    private readonly int[] _aoLevels = [0, 0, 0, 0];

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
        if (QuadFlipEnabled && _aoLevels[1] + _aoLevels[3] > _aoLevels[0] + _aoLevels[2])
        {
            triangles = CubeFaces.TrianglesDiagonal13;
        }

        foreach (int corner in triangles)
        {
            AddVertex(
                blockOrigin + CubeFaces.CornerPositions[face][corner],
                CubeFaces.NormalVectors[face],
                CubeFaces.CornerUvs[corner],
                new Vector2(layer, _aoLevels[corner]));
        }
    }
}
