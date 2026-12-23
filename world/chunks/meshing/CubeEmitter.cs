using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Block faces with ambient occlusion. UV2: x = texture layer, y = AO level (0..3).</summary>
public class CubeEmitter(BlockId[] blocks) : SurfaceEmitter
{
    /// <summary>
    /// Debug (chunk lab): false = always split quads along the same diagonal.
    /// Static, so the lab can flip it without threading a parameter through Chunk and the jobs.
    /// </summary>
    public static bool QuadFlipEnabled { get; set; } = true;

    /// <summary>
    /// Two leaf blocks side by side share one face instead of two: the canopy still looks full, with
    /// half the triangles inside it.
    /// </summary>
    private static readonly bool[] IsFaceDrawnInsideLeaves = Enumerable.Range(0, CubeFaces.Count)
        .Select(face => (BlockFace)face is BlockFace.Top or BlockFace.Front or BlockFace.Left)
        .ToArray();

    public void AddBlock(Vector3I local, BlockId blockId)
    {
        int index = ChunkData.CoordsToIndex(local);
        for (int face = 0; face < CubeFaces.Count; face++)
        {
            BlockId neighborId = blocks[index + ChunkMesher.NeighborOffsets[face]];
            bool isInsideLeaves = neighborId == blockId;
            if (BlockRegistry.IsOpaque(neighborId) || (isInsideLeaves && !IsFaceDrawnInsideLeaves[face]))
                continue;
            AddFace(local, face, BlockRegistry.GetFaceLayer(blockId, face), FaceAo.GetLevels(blocks, index, face));
        }
    }

    private void AddFace(Vector3 blockOrigin, int face, int layer, int[] aoLevels)
    {
        foreach (int corner in PickTriangles(aoLevels))
        {
            AddVertex(
                blockOrigin + CubeFaces.CornerPositions[face][corner],
                CubeFaces.NormalVectors[face],
                CubeFaces.CornerUvs[corner],
                new Vector2(layer, aoLevels[corner]));
        }
    }

    /// <summary>
    /// Cut along the diagonal whose corners look most alike, so a dark corner doesn't bleed along the
    /// diagonal.
    /// </summary>
    private static int[] PickTriangles(int[] aoLevels) =>
        QuadFlipEnabled && aoLevels[1] + aoLevels[3] > aoLevels[0] + aoLevels[2]
            ? CubeFaces.TrianglesDiagonal13
            : CubeFaces.TrianglesDiagonal02;
}
