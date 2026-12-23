using System.Collections.Generic;
using System.Numerics;
using Vector3I = Godot.Vector3I;

namespace VoxelTown;

/// <summary>
/// The blocks of a chunk that may have a face to draw: air and opaque blocks buried in opaque ones are
/// left out. Each column of blocks is a number where bit y is 1 if the block at height y counts, so a few
/// bit operations test 16 blocks at once. It's much faster than looking at the 6 neighbors of each block.
/// </summary>
public static class VisibleBlocks
{
    /// <summary>One number per column of ChunkData.Blocks, padding included. Bit 0 is the lowest block.</summary>
    private readonly record struct ColumnMasks(int[] Opaque, int[] SeeThrough);

    public static IEnumerable<Vector3I> FindIn(BlockId[] blocks)
    {
        ColumnMasks masks = ReadColumns(blocks);
        for (int z = 0; z < ChunkData.ChunkSize; z++)
        {
            for (int x = 0; x < ChunkData.ChunkSize; x++)
            {
                int column = x + ChunkData.PadSize + (z + ChunkData.PadSize) * ChunkData.DataSize;
                foreach (int y in ListOneBits(GetVisibleMask(masks, column)))
                {
                    yield return new Vector3I(x, y, z);
                }
            }
        }
    }

    private static ColumnMasks ReadColumns(BlockId[] blocks)
    {
        const int columnCount = ChunkData.DataSize * ChunkData.DataSize;
        ColumnMasks masks = new(new int[columnCount], new int[columnCount]);
        for (int index = 0; index < blocks.Length; index++)
        {
            BlockId blockId = blocks[index];
            if (blockId == BlockId.Air)
                continue;
            int[] mask = BlockRegistry.IsOpaque(blockId) ? masks.Opaque : masks.SeeThrough;
            mask[index / ChunkData.DataSize] |= 1 << (index % ChunkData.DataSize);
        }
        return masks;
    }

    /// <summary>Drops the padding too: bit 0 is the lowest of the chunk's own blocks.</summary>
    private static int GetVisibleMask(ColumnMasks masks, int column)
    {
        const int ownBlocks = (1 << ChunkData.ChunkSize) - 1;
        int[] opaque = masks.Opaque;
        int here = opaque[column];
        int beside = opaque[column - 1] & opaque[column + 1] & opaque[column - ChunkData.DataSize] & opaque[column + ChunkData.DataSize];
        int buried = beside & (here >> 1) & (here << 1);
        int visible = (here & ~buried) | masks.SeeThrough[column];
        return (visible >> ChunkData.PadSize) & ownBlocks;
    }

    private static IEnumerable<int> ListOneBits(int mask)
    {
        while (mask != 0)
        {
            yield return BitOperations.TrailingZeroCount(mask);
            mask &= mask - 1; // Clears the lowest 1.
        }
    }
}
