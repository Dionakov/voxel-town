using Godot;

namespace VoxelTown;

/// <summary>
/// The faces of water blocks that touch air or a see-through block. The surface sits below the
/// block's top, so the banks show.
/// </summary>
public class WaterEmitter(byte[] blocks) : SurfaceEmitter
{
    public const float SurfaceHeight = 0.85f;

    public void AddBlock(Vector3I local)
    {
        int index = ChunkData.CoordsToIndex(local);
        int blockAbove = blocks[index + ChunkMesher.NeighborOffsets[(int)BlockFace.Top]];
        float height = blockAbove == BlockRegistry.WaterId ? 1.0f : SurfaceHeight;
        for (int face = 0; face < CubeFaces.Count; face++)
        {
            int neighborId = blocks[index + ChunkMesher.NeighborOffsets[face]];
            // The surface shows even under a block: there's a gap between them.
            bool isHidden = face != (int)BlockFace.Top && BlockRegistry.IsOpaque(neighborId);
            if (neighborId == BlockRegistry.WaterId || isHidden)
                continue;
            AddFace(local, face, height);
        }
    }

    private void AddFace(Vector3 blockOrigin, int face, float height)
    {
        Vector3 scale = new(1.0f, height, 1.0f);
        foreach (int corner in CubeFaces.TrianglesDiagonal02)
        {
            AddVertex(
                blockOrigin + CubeFaces.CornerPositions[face][corner] * scale,
                CubeFaces.NormalVectors[face],
                CubeFaces.CornerUvs[corner],
                Vector2.Zero);
        }
    }
}
