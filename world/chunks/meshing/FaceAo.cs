using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>Ambient occlusion of a block face's 4 corners, from the blocks on the face's air side.</summary>
public static class FaceAo
{
    /// <summary>
    /// [face * 8 + slot]: index offsets in ChunkData.blocks of the 8 blocks around the block in front
    /// of the face, going around: slot 2k is the diagonal block of corner k, slot 2k + 1 the side block
    /// shared by corners k and k + 1.
    /// </summary>
    private static List<int> _ringOffsets = [];

    static FaceAo()
    {
        _ringOffsets = [];
        for (int face = 0; face < CubeFaces.Count; face++)
        {
            Vector3I normal = CubeFaces.Normals[face];
            // Directions from the face center to each corner (0 on the normal's axis): their
            // non-zero axes point at the corner's 2 side blocks, their sum at its corner block.
            Vector3 faceCenter = new Vector3(0.5f, 0.5f, 0.5f) + (Vector3)normal * 0.5f;
            List<Vector3I> cornerDirections = [];
            for (int corner = 0; corner < 4; corner++)
            {
                Vector3 position = CubeFaces.CornerPositions[face][corner];
                cornerDirections.Add((Vector3I)(position - faceCenter).Sign());
            }

            for (int corner = 0; corner < 4; corner++)
            {
                Vector3I direction = cornerDirections[corner];
                Vector3I nextDirection = cornerDirections[(corner + 1) % 4];
                // Two neighbor corners differ on one axis: the side they share keeps the other one.
                Vector3I side = new Vector3I(
                    direction.X == nextDirection.X ? direction.X : 0,
                    direction.Y == nextDirection.Y ? direction.Y : 0,
                    direction.Z == nextDirection.Z ? direction.Z : 0);
                _ringOffsets.Add(ChunkData.IndexOffset(normal + direction));
                _ringOffsets.Add(ChunkData.IndexOffset(normal + side));
            }
        }
    }

    /// <summary>
    /// AO level of one vertex from the 3 blocks it touches on the air side of its face.
    /// 3 = fully open, 0 = darkest. With both sides solid, the corner block is hidden: always 0.
    /// </summary>
    public static int VertexAo(bool side1, bool side2, bool corner)
    {
        if (side1 && side2)
            return 0;
        return 3 - ((side1 ? 1 : 0) + (side2 ? 1 : 0) + (corner ? 1 : 0));
    }

    /// <summary>Writes the AO level of each corner of the face of the block at index into levels (size 4).</summary>
    public static void Compute(int[] levels, byte[] blocks, int index, int face)
    {
        int ring = face * 8;
        bool corner0 = BlockRegistry.IsOpaque(blocks[index + _ringOffsets[ring]]);
        bool side01 = BlockRegistry.IsOpaque(blocks[index + _ringOffsets[ring + 1]]);
        bool corner1 = BlockRegistry.IsOpaque(blocks[index + _ringOffsets[ring + 2]]);
        bool side12 = BlockRegistry.IsOpaque(blocks[index + _ringOffsets[ring + 3]]);
        bool corner2 = BlockRegistry.IsOpaque(blocks[index + _ringOffsets[ring + 4]]);
        bool side23 = BlockRegistry.IsOpaque(blocks[index + _ringOffsets[ring + 5]]);
        bool corner3 = BlockRegistry.IsOpaque(blocks[index + _ringOffsets[ring + 6]]);
        bool side30 = BlockRegistry.IsOpaque(blocks[index + _ringOffsets[ring + 7]]);
        levels[0] = VertexAo(side30, side01, corner0);
        levels[1] = VertexAo(side01, side12, corner1);
        levels[2] = VertexAo(side12, side23, corner2);
        levels[3] = VertexAo(side23, side30, corner3);
    }
}
