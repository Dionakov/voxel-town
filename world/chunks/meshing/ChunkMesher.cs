using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Turns a chunk's blocks into mesh arrays. Pure data, safe on a worker thread: no Resource or
/// server calls.
/// </summary>
public static class ChunkMesher
{
    /// <summary>
    /// Two leaf blocks side by side share one face instead of two: the canopy still looks full, with
    /// half the triangles inside it. By face, 1 or 0.
    /// </summary>
    public static readonly byte[] IsFaceDrawnInsideLeaves = [1, 0, 1, 0, 1, 0];

    /// <summary>One number per column of ChunkData.blocks, padding included. Bit 0 is the lowest block.</summary>
    public class ColumnMasks
    {
        public int[] Opaque { get; set; } = [];
        public int[] SeeThrough { get; set; } = [];

        public ColumnMasks()
        {
            Opaque = new int[ChunkData.DataSize * ChunkData.DataSize];
            SeeThrough = new int[ChunkData.DataSize * ChunkData.DataSize];
        }
    }

    /// <summary>[face]: index offset, in ChunkData.blocks, of the block in front of the face (its air side).</summary>
    private static List<int> _neighborOffsets = [];

    static ChunkMesher()
    {
        _neighborOffsets = [];
        foreach (Vector3I normal in CubeFaces.Normals)
        {
            _neighborOffsets.Add(ChunkData.IndexOffset(normal));
        }
    }

    public static ChunkSurfaces Build(ChunkData chunkData, Vector3I chunkPosition = default)
    {
        byte[] blocks = chunkData.Blocks;
        CubeEmitter cubes = new(blocks);
        PlantEmitter plants = new(chunkPosition);
        WaterEmitter water = new();

        // Locals: much faster than members or static lookups in the hot loop.
        byte[] opaque = BlockRegistry.GetOpaqueTable();
        byte[] chunkMeshed = BlockRegistry.GetChunkMeshedTable();
        byte[] shapes = BlockRegistry.GetShapeTable();
        int[] faceLayers = BlockRegistry.GetFaceLayerTable();
        int[] neighborOffsets = _neighborOffsets.ToArray();

        // Only the chunk's own blocks are meshed. Their neighbors (and the AO ring, 1 more block
        // sideways) never leave the padding, so blocks[] is read directly, without bound checks.
        int[] visibleMasks = FindVisibleBlocks(blocks, opaque);
        for (int z = 0; z < ChunkData.ChunkSize; z++)
        {
            for (int x = 0; x < ChunkData.ChunkSize; x++)
            {
                int visibleMask = visibleMasks[x + z * ChunkData.ChunkSize];
                if (visibleMask == 0)
                    continue;
                int columnIndex = ChunkData.CoordsToIndex(new Vector3I(x, 0, z));
                for (int y = 0; y < ChunkData.ChunkSize; y++)
                {
                    if (((visibleMask >> y) & 1) == 0)
                        continue;
                    int index = columnIndex + y;
                    int blockId = blocks[index];
                    if (chunkMeshed[blockId] == 0)
                        continue;
                    if (shapes[blockId] == (int)BlockShape.Cross)
                    {
                        plants.AddPlant(new Vector3I(x, y, z), blockId);
                        continue;
                    }
                    if (shapes[blockId] == (int)BlockShape.Liquid)
                    {
                        water.AddBlock(new Vector3I(x, y, z), blocks, index, neighborOffsets);
                        continue;
                    }
                    int layersStart = blockId * CubeFaces.Count;
                    for (int face = 0; face < CubeFaces.Count; face++)
                    {
                        int neighborId = blocks[index + neighborOffsets[face]];
                        bool isHidden = opaque[neighborId] == 1;
                        bool isInsideLeaves = neighborId == blockId;
                        if (!isHidden && (!isInsideLeaves || IsFaceDrawnInsideLeaves[face] == 1))
                        {
                            cubes.AddFace(new Vector3(x, y, z), index, face, faceLayers[layersStart + face]);
                        }
                    }
                }
            }
        }

        return new ChunkSurfaces(cubes.ToArrays(), plants.ToArrays(), water.ToArrays());
    }

    /// <summary>
    /// One number per column of the chunk (x + z * ChunkSize). Bit y is 1 where a block may have a face
    /// to draw: opaque blocks buried in opaque ones and air are left out. Testing a whole column with
    /// a few bit operations is much faster than looking at the 6 neighbors of each block.
    /// </summary>
    private static int[] FindVisibleBlocks(byte[] blocks, byte[] opaque) =>
        RemoveBuriedBlocks(ReadColumns(blocks, opaque));

    private static ChunkMesher.ColumnMasks ReadColumns(byte[] blocks, byte[] opaque)
    {
        ChunkMesher.ColumnMasks masks = new();
        int index = 0;
        for (int column = 0; column < masks.Opaque.Length; column++)
        {
            int opaqueMask = 0;
            int seeThroughMask = 0;
            for (int bit = 0; bit < ChunkData.DataSize; bit++)
            {
                int blockId = blocks[index + bit];
                if (blockId == BlockRegistry.AirId)
                    continue;
                if (opaque[blockId] == 1)
                {
                    opaqueMask |= 1 << bit;
                }
                else
                {
                    seeThroughMask |= 1 << bit;
                }
            }
            masks.Opaque[column] = opaqueMask;
            masks.SeeThrough[column] = seeThroughMask;
            index += ChunkData.DataSize;
        }
        return masks;
    }

    /// <summary>Drops the padding too: only the chunk's own blocks are left.</summary>
    private static int[] RemoveBuriedBlocks(ChunkMesher.ColumnMasks masks)
    {
        int size = ChunkData.DataSize;
        int[] opaqueMasks = masks.Opaque;
        int[] visibleMasks = new int[ChunkData.ChunkSize * ChunkData.ChunkSize];
        const int ownBlocks = (1 << ChunkData.ChunkSize) - 1;
        for (int z = 0; z < ChunkData.ChunkSize; z++)
        {
            for (int x = 0; x < ChunkData.ChunkSize; x++)
            {
                int column = x + ChunkData.PadSize + (z + ChunkData.PadSize) * size;
                int here = opaqueMasks[column];
                int around = opaqueMasks[column - 1] & opaqueMasks[column + 1] & opaqueMasks[column - size] & opaqueMasks[column + size];
                int buried = around & (here >> 1) & (here << 1);
                visibleMasks[x + z * ChunkData.ChunkSize] = ((here & ~buried) | masks.SeeThrough[column]) >> ChunkData.PadSize & ownBlocks;
            }
        }
        return visibleMasks;
    }
}
