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
    public byte[] Blocks { get; set; } = [];
    public int AirCount { get; set; }

    public ChunkCanvas(byte[] terrainBlocks, int terrainAirCount)
    {
        Blocks = terrainBlocks;
        AirCount = terrainAirCount;
    }

    public int GetBlock(Vector3I local) =>
        ChunkData.AreCoordsOutOfBounds(local) ? BlockRegistry.AirId : Blocks[ChunkData.CoordsToIndex(local)];

    /// <summary>
    /// Writes over air only, except that an opaque block replaces a see-through one: a trunk goes
    /// through another tree's canopy.
    /// </summary>
    public void PutOverAir(Vector3I local, int blockId)
    {
        Debug.Assert(blockId != BlockRegistry.AirId, "Block id may not be air");
        if (ChunkData.AreCoordsOutOfBounds(local))
            return;
        int index = ChunkData.CoordsToIndex(local);
        int currentId = Blocks[index];
        if (currentId == BlockRegistry.AirId)
        {
            Blocks[index] = (byte)blockId;
            if (ChunkData.IsInsideChunk(local))
            {
                AirCount -= 1;
            }
        }
        else if (BlockRegistry.IsOpaque(blockId) && !BlockRegistry.IsOpaque(currentId) && !BlockRegistry.IsNodePart(currentId))
        {
            Blocks[index] = (byte)blockId;
        }
    }

    /// <summary>Writes whatever was there.</summary>
    public void ForcePut(Vector3I local, int blockId)
    {
        Debug.Assert(blockId != BlockRegistry.AirId, "Block id may not be air");
        if (ChunkData.AreCoordsOutOfBounds(local))
            return;
        int index = ChunkData.CoordsToIndex(local);
        if (Blocks[index] == BlockRegistry.AirId && ChunkData.IsInsideChunk(local))
        {
            AirCount -= 1;
        }
        Blocks[index] = (byte)blockId;
    }

    /// <summary>Any block, air included, except those of resource nodes.</summary>
    public void Replace(Vector3I local, int blockId)
    {
        int index = ChunkData.CoordsToIndex(local);
        if (BlockRegistry.IsNodePart(Blocks[index]))
            return;
        if (blockId == BlockRegistry.AirId)
        {
            Dig(local);
        }
        else
        {
            ForcePut(local, blockId);
        }
    }

    /// <summary>Opaque blocks only, except those of resource nodes.</summary>
    public void ReplaceRock(Vector3I local, int blockId)
    {
        int index = ChunkData.CoordsToIndex(local);
        if (BlockRegistry.IsOpaque(Blocks[index]) && !BlockRegistry.IsNodePart(Blocks[index]))
        {
            Blocks[index] = (byte)blockId;
        }
    }

    /// <summary>Leaves air, except in the blocks of resource nodes.</summary>
    public void Dig(Vector3I local)
    {
        int index = ChunkData.CoordsToIndex(local);
        if (Blocks[index] == BlockRegistry.AirId || BlockRegistry.IsNodePart(Blocks[index]))
            return;
        Blocks[index] = (byte)BlockRegistry.AirId;
        if (ChunkData.IsInsideChunk(local))
        {
            AirCount += 1;
        }
    }

    public ChunkData ToChunkData(List<Vector3I> nodeAnchors)
    {
        ChunkData data = new(Blocks, AirCount, false);
        data.NodeAnchors = nodeAnchors;
        data.IsEnclosed = ChunkData.ComputeIsEnclosed(data);
        return data;
    }
}
