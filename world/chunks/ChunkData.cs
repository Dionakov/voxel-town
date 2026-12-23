using System.Collections.Generic;
using System.Linq;
using System;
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
    public static int[] CoordsWithPadding { get; set; } = [.. Enumerable.Range(-PadSize, ChunkSize + PadSize - -PadSize)];

    [Export]
    public byte[] Blocks { get; set; } = [];
    /// <summary>Number of air blocks inside the chunk (padding not included). Kept up to date by SetBlock().</summary>
    public int AirCount { get; set; }
    /// <summary>True when every padding block is opaque: nothing inside can be seen, so there is nothing to mesh.</summary>
    public bool IsEnclosed { get; set; }
    /// <summary>
    /// Local positions of the resource node anchors inside the chunk (not the padding): the chunk
    /// that owns the anchor shows the boulder. Set by the generator, never changed after.
    /// </summary>
    public List<Vector3I> NodeAnchors { get; set; } = [];

    public static int CoordsToIndex(Vector3I coords) =>
        coords.Y + 1 + ((coords.X + 1) * DataSize) + ((coords.Z + 1) * DataSize * DataSize);

    /// <summary>How far apart, in blocks, two blocks offset by this many blocks are.</summary>
    public static int IndexOffset(Vector3I offset) => offset.X * StrideX + offset.Y * StrideY + offset.Z * StrideZ;

    public static bool AreCoordsOutOfBounds(Vector3I coords) =>
        coords != coords.Clamp(-PadSize, ChunkSize + PadSize - 1);

    /// <summary>True for the chunk's own blocks, false for the padding (blocks owned by neighbors).</summary>
    public static bool IsInsideChunk(Vector3I coords) => coords == coords.Clamp(0, ChunkSize - 1);

    public ChunkData(byte[] allBlocks, int airCount, bool isEnclosed)
    {
        Blocks = allBlocks;
        AirCount = airCount;
        IsEnclosed = isEnclosed;
    }

    public static ChunkData FilledWith(int blockId)
    {
        byte[] allBlocks = new byte[DataBlockCount];
        Array.Fill(allBlocks, (byte)blockId);
        ChunkData data = new(allBlocks, blockId == BlockRegistry.AirId ? ChunkBlockCount : 0, false);
        data.IsEnclosed = ComputeIsEnclosed(data);
        return data;
    }

    public ChunkData Duplicate()
    {
        ChunkData copy = new([.. Blocks], AirCount, IsEnclosed);
        copy.NodeAnchors = [.. NodeAnchors];
        return copy;
    }

    public bool IsEmpty() => AirCount == ChunkData.ChunkBlockCount;

    public bool NeedsMesh() => !IsEmpty() && !IsEnclosed;

    /// <summary>Walks the padding shell only (the 6 faces, edges and corners around the chunk).</summary>
    public static bool ComputeIsEnclosed(ChunkData chunkData)
    {
        byte[] allBlocks = chunkData.Blocks;
        if (allBlocks.Count(value => value == (byte)BlockRegistry.StoneId) == allBlocks.Length)
            return true;
        byte[] opaque = BlockRegistry.GetOpaqueTable();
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
                    if (opaque[allBlocks[columnStart + y]] == 0)
                        return false;
                }
                columnStart += DataSize;
            }
        }
        return true;
    }

    public int GetBlock(Vector3I coords)
    {
        if (AreCoordsOutOfBounds(coords))
            return BlockRegistry.AirId;

        return Blocks[CoordsToIndex(coords)];
    }

    public void SetBlock(Vector3I coords, int blockId)
    {
        if (AreCoordsOutOfBounds(coords))
        {
            GD.PrintErr("Attempted to access out of bounds block at ", coords);
            return;
        }

        int index = CoordsToIndex(coords);
        int previousBlockId = Blocks[index];
        if (previousBlockId == blockId)
            return;
        Blocks[index] = (byte)blockId;

        if (IsInsideChunk(coords))
        {
            if (previousBlockId == BlockRegistry.AirId)
            {
                AirCount -= 1;
            }
            else if (blockId == BlockRegistry.AirId)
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

    public void Foreach(Action<Vector3I, int> callable)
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
