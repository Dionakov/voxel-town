using Godot;

namespace VoxelTown;

/// <summary>
/// Conversions between the kinds of positions in the world:
/// - world position (Vector3, meters): where a node is
/// - block position (Vector3i): the block at (x, y, z) fills the cube from (x, y, z) to (x + 1, y + 1, z + 1)
/// - chunk position (Vector3i): which chunk, counted in chunks
/// - local position (Vector3i, 0 to ChunkSize - 1): where a block is inside its chunk
/// Always floor, never truncate: x = -0.3 is block -1, chunk -1, local 15.
/// </summary>
public static class WorldCoords
{
    public static Vector3I WorldToBlock(Vector3 worldPosition) => (Vector3I)worldPosition.Floor();

    public static Vector3I WorldToChunk(Vector3 worldPosition) => BlockToChunk(WorldToBlock(worldPosition));

    public static Vector3I WorldToLocal(Vector3 worldPosition) => BlockToLocal(WorldToBlock(worldPosition));

    public static Vector3I BlockToChunk(Vector3I blockPosition) =>
        (Vector3I)((Vector3)blockPosition / ChunkData.ChunkSize).Floor();

    public static Vector3I BlockToLocal(Vector3I blockPosition)
    {
        return new Vector3I(
            Mathf.PosMod(blockPosition.X, ChunkData.ChunkSize),
            Mathf.PosMod(blockPosition.Y, ChunkData.ChunkSize),
            Mathf.PosMod(blockPosition.Z, ChunkData.ChunkSize)
        );
    }

    /// <summary>The chunk's first block (its corner with the smallest coordinates).</summary>
    public static Vector3I ChunkToBlock(Vector3I chunkPosition) => chunkPosition * ChunkData.ChunkSize;
}
