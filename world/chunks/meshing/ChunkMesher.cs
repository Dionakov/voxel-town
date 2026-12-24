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
    /// <summary>[face]: index offset, in ChunkData.Blocks, of the block in front of the face (its air side).</summary>
    public static readonly int[] NeighborOffsets = CubeFaces.Normals.Select(ChunkData.IndexOffset).ToArray();

    public static ChunkSurfaces Build(ChunkData chunk, Vector3I chunkPosition = default)
    {
        BlockId[] blocks = chunk.Blocks;
        CubeEmitter cubes = new(blocks);
        PlantEmitter plants = new(chunkPosition);
        WaterEmitter water = new(blocks);

        foreach (Vector3I local in VisibleBlocks.FindIn(blocks))
        {
            BlockId blockId = blocks[ChunkData.CoordsToIndex(local)];
            if (!BlockRegistry.IsChunkMeshed(blockId))
                continue;
            switch (BlockRegistry.GetShape(blockId))
            {
                case BlockShape.Cube:
                    cubes.AddBlock(local, blockId);
                    break;
                case BlockShape.Cross:
                    plants.AddPlant(local, blockId);
                    break;
                case BlockShape.Model:
                    cubes.AddModel(local, ListModelVertices(blocks, local, blockId));
                    break;
                case BlockShape.Liquid:
                    water.AddBlock(local);
                    break;
            }
        }

        return new ChunkSurfaces(cubes.ToArrays(), plants.ToArrays(), water.ToArrays());
    }

    private static IEnumerable<ModelVertex> ListModelVertices(BlockId[] blocks, Vector3I local, BlockId blockId)
    {
        int index = ChunkData.CoordsToIndex(local);
        return BlockModel.ListVertices(blockId, offset => blocks[index + ChunkData.IndexOffset(offset)]);
    }
}
