using System.Collections.Generic;
using System.Diagnostics;
using Godot;

namespace VoxelTown;

/// <summary>
/// A chunk's 18³ blocks while features are drawn over the terrain. Writes outside the 18³ array
/// are dropped, so a feature can be drawn whole from any chunk it touches. Keeps AirCount (the
/// chunk's own air blocks, padding excluded) in step with the writes.
/// </summary>
public class ChunkCanvas
{
    public BlockId[] Blocks { get; set; }
    public int AirCount { get; private set; }

    public ChunkCanvas(BlockId[] terrainBlocks, int terrainAirCount)
    {
        Blocks = terrainBlocks;
        AirCount = terrainAirCount;
    }

    public BlockId GetBlock(Vector3I local) =>
        ChunkData.AreCoordsOutOfBounds(local) ? BlockId.Air : Blocks[ChunkData.CoordsToIndex(local)];

    /// <summary>
    /// Writes over air only, except that an opaque block replaces a see-through one: a trunk goes
    /// through another tree's canopy.
    /// </summary>
    public void PutOverAir(Vector3I local, BlockId blockId)
    {
        Debug.Assert(blockId != BlockId.Air, "Block id may not be air");
        if (ChunkData.AreCoordsOutOfBounds(local))
            return;
        int index = ChunkData.CoordsToIndex(local);
        BlockId currentId = Blocks[index];
        if (currentId == BlockId.Air)
        {
            Blocks[index] = blockId;
            if (ChunkData.IsInsideChunk(local))
            {
                AirCount -= 1;
            }
        }
        else if (BlockRegistry.IsOpaque(blockId) && !BlockRegistry.IsOpaque(currentId) && !BlockRegistry.IsNodePart(currentId))
        {
            Blocks[index] = blockId;
        }
    }

    /// <summary>Writes the block, whatever was there before.</summary>
    public void ForcePut(Vector3I local, BlockId blockId)
    {
        Debug.Assert(blockId != BlockId.Air, "Block id may not be air");
        if (ChunkData.AreCoordsOutOfBounds(local))
            return;
        int index = ChunkData.CoordsToIndex(local);
        if (Blocks[index] == BlockId.Air && ChunkData.IsInsideChunk(local))
        {
            AirCount -= 1;
        }
        Blocks[index] = blockId;
    }

    /// <summary>Replaces any block, even air, except the blocks of resource nodes.</summary>
    public void Replace(Vector3I local, BlockId blockId)
    {
        int index = ChunkData.CoordsToIndex(local);
        if (BlockRegistry.IsNodePart(Blocks[index]))
            return;
        if (blockId == BlockId.Air)
        {
            Dig(local);
        }
        else
        {
            ForcePut(local, blockId);
        }
    }

    /// <summary>Replaces opaque blocks only, except the blocks of resource nodes.</summary>
    public void ReplaceRock(Vector3I local, BlockId blockId)
    {
        int index = ChunkData.CoordsToIndex(local);
        if (BlockRegistry.IsOpaque(Blocks[index]) && !BlockRegistry.IsNodePart(Blocks[index]))
        {
            Blocks[index] = blockId;
        }
    }

    /// <summary>Empties the cell, unless it is part of a resource node.</summary>
    public void Dig(Vector3I local)
    {
        int index = ChunkData.CoordsToIndex(local);
        if (Blocks[index] == BlockId.Air || BlockRegistry.IsNodePart(Blocks[index]))
            return;
        Blocks[index] = BlockId.Air;
        if (ChunkData.IsInsideChunk(local))
        {
            AirCount += 1;
        }
    }

    public ChunkData ToChunkData(IReadOnlyList<Vector3I> nodeAnchors)
    {
        ChunkData data = new(Blocks, AirCount, false) { NodeAnchors = nodeAnchors };
        data.IsEnclosed = ChunkData.ComputeIsEnclosed(data);
        return data;
    }
}
