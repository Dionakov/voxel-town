using Godot;

namespace VoxelTown;

/// <summary>
/// The faces of water blocks that touch air or a see-through block. The surface sits below the
/// block's top, so the banks show.
/// </summary>
public class WaterEmitter : SurfaceEmitter
{
    public const double SurfaceHeight = 0.85;

    public void AddBlock(Vector3I local, byte[] blocks, int index, int[] neighborOffsets)
    {
        byte[] opaque = BlockRegistry.GetOpaqueTable();
        int blockAbove = blocks[index + neighborOffsets[(int)BlockFace.Top]];
        double height = blockAbove == BlockRegistry.WaterId ? 1.0 : SurfaceHeight;
        for (int face = 0; face < CubeFaces.Count; face++)
        {
            int neighborId = blocks[index + neighborOffsets[face]];
            if (neighborId == BlockRegistry.WaterId)
                continue;
            // The surface shows even under a block: there's a gap between them.
            if (face != (int)BlockFace.Top && opaque[neighborId] == 1)
                continue;
            AddFace((Vector3)local, face, height);
        }
    }

    private void AddFace(Vector3 blockOrigin, int face, double height)
    {
        foreach (int corner in CubeFaces.TrianglesDiagonal02)
        {
            Vector3 position = CubeFaces.CornerPositions[face * 4 + corner];
            position.Y *= (float)height;
            _vertices.Add(blockOrigin + position);
            _normals.Add(CubeFaces.NormalVectors[face]);
            _uvs.Add(CubeFaces.CornerUvs[corner]);
            _uvs2.Add(Vector2.Zero);
        }
    }
}
