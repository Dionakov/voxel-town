using System.Collections.Generic;
using System.Linq;
using System;
using System.Runtime.InteropServices;
using Godot;

namespace VoxelTown;

public class ChunkData
{
    public const int ChunkSize = 16;
    public const int PadSize = 1; // number of rows/cols of blocks around the chunk belonging to neighbors, per side par axis
    public const int DataSize = ChunkSize + 2 * PadSize;
    public const int ChunkBlockCount = ChunkSize * ChunkSize * ChunkSize;
    public const int DataBlockCount = DataSize * DataSize * DataSize;
    public const int NeighborBlockCount = DataBlockCount - ChunkBlockCount;
    /// <summary>Index step in blocks for +1 on each axis (see CoordsToIndex()).</summary>
    public const int StrideY = 1;
    public const int StrideX = DataSize;
    public const int StrideZ = DataSize * DataSize;

    /// <summary>Every local coordinate stored along one axis, from -1 to 16.</summary>
    public static IReadOnlyList<int> CoordsWithPadding { get; } = [.. Enumerable.Range(-PadSize, ChunkSize + PadSize - -PadSize)];

    [Export]
    public BlockId[] Blocks { get; set; } = [];
    /// <summary>Number of air blocks inside the chunk (padding not included). Kept up to date by SetBlock().</summary>
    public int AirCount { get; set; }
    /// <summary>True when every padding block is opaque: nothing inside can be seen, so there is nothing to mesh.</summary>
    public bool IsEnclosed { get; set; }
    /// <summary>
    /// Local positions of the resource node anchors inside the chunk (not the padding): the chunk
    /// that owns the anchor shows the boulder. Set by the generator, never changed after.
    /// </summary>
    public IReadOnlyList<Vector3I> NodeAnchors { get; init; } = [];

    public static int CoordsToIndex(Vector3I coords) =>
        coords.Y + 1 + ((coords.X + 1) * DataSize) + ((coords.Z + 1) * DataSize * DataSize);

    /// <summary>How far apart two blocks are in the Blocks array, if their positions differ by this offset.</summary>
    public static int IndexOffset(Vector3I offset) => offset.X * StrideX + offset.Y * StrideY + offset.Z * StrideZ;

    public static bool AreCoordsOutOfBounds(Vector3I coords) =>
        coords != coords.Clamp(-PadSize, ChunkSize + PadSize - 1);

    /// <summary>True for the chunk's own blocks, false for the padding (blocks owned by neighbors).</summary>
    public static bool IsInsideChunk(Vector3I coords) => coords == coords.Clamp(0, ChunkSize - 1);

    public ChunkData(BlockId[] allBlocks, int airCount, bool isEnclosed)
    {
        Blocks = allBlocks;
        AirCount = airCount;
        IsEnclosed = isEnclosed;
    }

    public static ChunkData FilledWith(BlockId blockId)
    {
        BlockId[] allBlocks = new BlockId[DataBlockCount];
        Array.Fill(allBlocks, blockId);
        ChunkData data = new(allBlocks, blockId == BlockId.Air ? ChunkBlockCount : 0, false);
        data.IsEnclosed = ComputeIsEnclosed(data);
        return data;
    }

    public ChunkData Duplicate()
    {
        return new ChunkData([.. Blocks], AirCount, IsEnclosed) { NodeAnchors = NodeAnchors };
    }

    public bool IsEmpty() => AirCount == ChunkBlockCount;

    public bool NeedsMesh() => !IsEmpty() && !IsEnclosed;

    /// <summary>Walks the padding shell only (the 6 faces, edges and corners around the chunk).</summary>
    public static bool ComputeIsEnclosed(ChunkData chunkData)
    {
        BlockId[] allBlocks = chunkData.Blocks;
        if (allBlocks.Count(value => value == BlockId.Stone) == allBlocks.Length)
            return true;
        const int last = DataSize - 1;
        int columnStart = 0;
        for (int z = 0; z < DataSize; z++)
        {
            for (int x = 0; x < DataSize; x++)
            {
                bool isInnerColumn = x > 0 && x < last && z > 0 && z < last;
                // An inner column only has padding at its two ends.
                for (int y = 0; y < DataSize; y += isInnerColumn ? last : 1)
                {
                    if (!BlockRegistry.IsOpaque(allBlocks[columnStart + y]))
                        return false;
                }
                columnStart += DataSize;
            }
        }
        return true;
    }

    public BlockId GetBlock(Vector3I coords)
    {
        if (AreCoordsOutOfBounds(coords))
            return BlockId.Air;

        return Blocks[CoordsToIndex(coords)];
    }

    public void SetBlock(Vector3I coords, BlockId blockId)
    {
        if (AreCoordsOutOfBounds(coords))
        {
            GD.PrintErr("Attempted to access out of bounds block at ", coords);
            return;
        }

        int index = CoordsToIndex(coords);
        BlockId previousBlockId = Blocks[index];
        if (previousBlockId == blockId)
            return;
        Blocks[index] = blockId;

        if (IsInsideChunk(coords))
        {
            if (previousBlockId == BlockId.Air)
            {
                AirCount -= 1;
            }
            else if (blockId == BlockId.Air)
            {
                AirCount += 1;
            }
        }
        else
        {
            // Only the padding decides IsEnclosed.
            if (!BlockRegistry.IsOpaque(blockId))
            {
                IsEnclosed = false;
            }
            else if (!IsEnclosed)
            {
                IsEnclosed = ComputeIsEnclosed(this);
            }
        }
    }

    /// <summary>
    /// The local positions of all the blocks of the wanted types, without the padding. Optimized for speed, because
    /// villagers search hundreds of chunks at once.
    /// </summary>
    public List<Vector3I> ListBlocks(IReadOnlySet<BlockId> wanted)
    {
        List<Vector3I> positions = [];
        byte[] ids = wanted.Select(id => id.Value).ToArray();
        ReadOnlySpan<byte> allBlocks = MemoryMarshal.Cast<BlockId, byte>(Blocks);
        // Most chunks contain none of the wanted blocks, and ContainsAny() checks many blocks at once.
        if (!allBlocks.ContainsAny(ids))
            return positions;
        for (int z = 0; z < ChunkSize; z++)
        {
            for (int x = 0; x < ChunkSize; x++)
            {
                ReadOnlySpan<byte> column = allBlocks.Slice(CoordsToIndex(new Vector3I(x, 0, z)), ChunkSize);
                if (!column.ContainsAny(ids))
                    continue;
                for (int y = 0; y < ChunkSize; y++)
                {
                    if (ids.Contains(column[y]))
                    {
                        positions.Add(new Vector3I(x, y, z));
                    }
                }
            }
        }
        return positions;
    }

    public void Foreach(Action<Vector3I, BlockId> callable)
    {
        for (int z = 0; z < ChunkSize; z++)
        {
            for (int x = 0; x < ChunkSize; x++)
            {
                for (int y = 0; y < ChunkSize; y++)
                {
                    Vector3I coords = new Vector3I(x, y, z);
                    callable(coords, GetBlock(coords));
                }
            }
        }
    }
}
