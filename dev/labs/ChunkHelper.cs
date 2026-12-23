using System;
using Godot;

namespace VoxelTown;

public static class ChunkHelper
{
    public static ChunkData FillOneCube()
    {
        ChunkData data = TerrainGenerator.EmptyChunk.Duplicate();
        data.SetBlock(new Vector3I(8, 8, 8), BlockRegistry.GrassId);
        return data;
    }

    public static ChunkData FillCheckerboard()
    {
        ChunkData data = TerrainGenerator.EmptyChunk.Duplicate();
        data.Foreach((coords, _) =>
        {
            int x = coords.X;
            int y = coords.Y;
            int z = coords.Z;

            if (x % 2 != y % 2 && z % 2 == y % 2)
            {
                data.SetBlock(coords, BlockRegistry.StoneId);
            }
        });
        return data;
    }

    public static ChunkData FillNormal(Vector3I chunkPosition) => new TerrainGenerator(3923, WorldContent.Load()).Generate(chunkPosition);

    public static ChunkData FillFull() => TerrainGenerator.StoneChunk.Duplicate();

    public static ChunkData FillOneBlockOnFloor()
    {
        ChunkData data = FillY(0);
        data.SetBlock(new Vector3I(7, 1, 7), BlockRegistry.GrassId);
        return data;
    }

    public static ChunkData FillY(int y, int blockType = BlockRegistry.GrassId, ChunkData? data = null)
    {
        data ??= TerrainGenerator.EmptyChunk.Duplicate();
        for (int x = 0; x < ChunkData.ChunkSize; x++)
        {
            for (int z = 0; z < ChunkData.ChunkSize; z++)
            {
                data.SetBlock(new Vector3I(x, y, z), blockType);
            }
        }
        return data;
    }

    public static ChunkData FillX(int x, int blockType = BlockRegistry.GrassId, ChunkData? data = null)
    {
        data ??= TerrainGenerator.EmptyChunk.Duplicate();
        for (int y = 0; y < ChunkData.ChunkSize; y++)
        {
            for (int z = 0; z < ChunkData.ChunkSize; z++)
            {
                data.SetBlock(new Vector3I(x, y, z), blockType);
            }
        }
        return data;
    }

    public static ChunkData FillZ(int z, int blockType = BlockRegistry.GrassId, ChunkData? data = null)
    {
        data ??= TerrainGenerator.EmptyChunk.Duplicate();
        for (int x = 0; x < ChunkData.ChunkSize; x++)
        {
            for (int y = 0; y < ChunkData.ChunkSize; y++)
            {
                data.SetBlock(new Vector3I(x, y, z), blockType);
            }
        }
        return data;
    }

    public static ChunkData FillOneBlockStep()
    {
        ChunkData data = FillY(0);

        for (int x = 0; x < 6; x++)
        {
            for (int z = 0; z < ChunkData.ChunkSize; z++)
            {
                data.SetBlock(new Vector3I(x, 1, z), BlockRegistry.GrassId);
            }
        }

        return data;
    }

    public static ChunkData FillOneBlockPit()
    {
        ChunkData data = FillY(0);
        data = FillY(1, BlockRegistry.GrassId, data);
        for (int x = 1; x < ChunkData.ChunkSize - 1; x++)
        {
            for (int z = 1; z < ChunkData.ChunkSize - 1; z++)
            {
                data.SetBlock(new Vector3I(x, 1, z), BlockRegistry.AirId);
            }
        }
        return data;
    }

    public static ChunkData FillInsideCorner()
    {
        ChunkData data = FillY(0);
        data = FillX(0, BlockRegistry.StoneId, data);
        data = FillZ(0, BlockRegistry.StoneId, data);
        return data;
    }

    public static ChunkData FillTwoBlockWideTunnel()
    {
        ChunkData data = FillY(0);
        data = FillX(6, BlockRegistry.StoneId, data);
        data = FillX(9, BlockRegistry.StoneId, data);
        return data;
    }

    /// <summary>
    /// Shapes that cross the chunk border: build the lab chunk at Vector3i.ZERO and its
    /// +X, +Z and +X+Z neighbors from the same shape, then check the AO is continuous across the seams.
    /// </summary>
    public static ChunkData FillBorderCrossing(Vector3I chunkPosition = default) =>
        FillWorldShape(BorderCrossingShape, chunkPosition);

    /// <summary>
    /// Fills the whole 18³ data, padding included, from shape(world block position) -> block id, like
    /// TerrainGenerator.generate(): chunks built from the same shape agree on the blocks they share.
    /// </summary>
    public static ChunkData FillWorldShape(Func<Vector3I, int> shape, Vector3I chunkPosition)
    {
        Vector3I chunkStart = chunkPosition * ChunkData.ChunkSize;
        byte[] blocks = new byte[ChunkData.DataBlockCount];
        int airCount = 0;
        foreach (int z in ChunkData.CoordsWithPadding)
        {
            foreach (int x in ChunkData.CoordsWithPadding)
            {
                foreach (int y in ChunkData.CoordsWithPadding)
                {
                    Vector3I localPosition = new Vector3I(x, y, z);
                    int blockId = shape(chunkStart + localPosition);
                    blocks[ChunkData.CoordsToIndex(localPosition)] = (byte)blockId;
                    if (blockId == BlockRegistry.AirId && ChunkData.IsInsideChunk(localPosition))
                    {
                        airCount += 1;
                    }
                }
            }
        }
        ChunkData data = new(blocks, airCount, false);
        data.IsEnclosed = ChunkData.ComputeIsEnclosed(data);
        return data;
    }

    /// <summary>World block positions. The lab chunk is x, z in 0..15: its borders are at x = 16 and z = 16.</summary>
    private static int BorderCrossingShape(Vector3I blockPosition)
    {
        if (blockPosition.Y == 0)
            return BlockRegistry.GrassId;
        if (blockPosition.Y != 1)
            return BlockRegistry.AirId;
        int x = blockPosition.X;
        int z = blockPosition.Z;
        // A wall straddling the +X border: half in the lab chunk, half in its neighbor.
        if (x >= 15 && x <= 16 && z >= 2 && z <= 5)
            return BlockRegistry.StoneId;
        // A block just across the +X border: the lab chunk only knows it from its padding.
        if (x == 16 && z == 9)
            return BlockRegistry.StoneId;
        // A block just inside the border: its AO ring spills into the +X neighbor.
        if (x == 15 && z == 12)
            return BlockRegistry.StoneId;
        // A block in the corner shared by the 4 chunks: the lab chunk only sees it in its padding's
        // corner, as the diagonal block of one vertex of its floor face at (15, 0, 15).
        if (x == 16 && z == 16)
            return BlockRegistry.StoneId;
        // A step crossing the +Z border.
        if (x >= 3 && x <= 7 && z >= 14)
            return BlockRegistry.GrassId;
        return BlockRegistry.AirId;
    }
}
