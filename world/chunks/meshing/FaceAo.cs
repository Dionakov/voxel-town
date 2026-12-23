using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Ambient occlusion of a block face's 4 corners, from the 8 blocks around the block in front of the face.
/// Levels go from 0 (darkest) to 3 (fully open).
/// </summary>
public static class FaceAo
{
    private const int RingSize = 8;

    /// <summary>
    /// [face][slot]: index offsets in ChunkData.Blocks of the 8 blocks, going around: slot 2k is the
    /// diagonal block of corner k, slot 2k + 1 the side block shared by corners k and k + 1.
    /// </summary>
    private static readonly int[][] RingOffsets = Enumerable.Range(0, CubeFaces.Count).Select(ListRingOffsets).ToArray();

    /// <summary>
    /// The levels of the 4 corners for each of the 256 ways to fill the ring: bit k of the index is 1 when
    /// the block in slot k is opaque.
    /// </summary>
    private static readonly int[][] LevelsByRing = Enumerable.Range(0, 1 << RingSize)
        .Select(ring => Enumerable.Range(0, 4).Select(corner => GetCornerLevel(ring, corner)).ToArray())
        .ToArray();

    /// <summary>[corner] -> level, for one face of the block at index.</summary>
    public static int[] GetLevels(BlockId[] blocks, int index, int face)
    {
        int[] offsets = RingOffsets[face];
        int ring = 0;
        for (int slot = 0; slot < RingSize; slot++)
        {
            if (BlockRegistry.IsOpaque(blocks[index + offsets[slot]]))
            {
                ring |= 1 << slot;
            }
        }
        return LevelsByRing[ring];
    }

    /// <summary>
    /// The level of one vertex from the 3 blocks it touches on the air side of its face.
    /// With both sides solid, the corner block is hidden: always 0.
    /// </summary>
    public static int VertexAo(bool side1, bool side2, bool corner) =>
        side1 && side2 ? 0 : 3 - new[] { side1, side2, corner }.Count(isSolid => isSolid);

    private static int GetCornerLevel(int ring, int corner)
    {
        bool IsSolid(int slot) => ((ring >> (slot % RingSize)) & 1) == 1;
        return VertexAo(IsSolid(2 * corner + 7), IsSolid(2 * corner + 1), IsSolid(2 * corner));
    }

    private static int[] ListRingOffsets(int face)
    {
        Vector3I normal = CubeFaces.Normals[face];
        // Directions from the face center to each corner (0 on the normal's axis): their
        // non-zero axes point at the corner's 2 side blocks, their sum at its corner block.
        Vector3 faceCenter = new Vector3(0.5f, 0.5f, 0.5f) + (Vector3)normal * 0.5f;
        Vector3I[] directions = CubeFaces.CornerPositions[face]
            .Select(position => (Vector3I)(position - faceCenter).Sign())
            .ToArray();
        return Enumerable.Range(0, 4)
            .SelectMany(corner => new[] { directions[corner], GetSharedSide(directions[corner], directions[(corner + 1) % 4]) })
            .Select(direction => ChunkData.IndexOffset(normal + direction))
            .ToArray();
    }

    /// <summary>Two neighbor corners differ on one axis: the side they share keeps the other one.</summary>
    private static Vector3I GetSharedSide(Vector3I direction, Vector3I nextDirection) => new(
        direction.X == nextDirection.X ? direction.X : 0,
        direction.Y == nextDirection.Y ? direction.Y : 0,
        direction.Z == nextDirection.Z ? direction.Z : 0);
}
