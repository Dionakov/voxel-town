using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>
/// Patches where the ground is made of something else than the biome's surface block. Nothing small
/// grows there.
/// </summary>
public class GroundPatchPlacer
{
    public const double Frequency = 0.045;

    private readonly FastNoiseLite _noise = new();

    public GroundPatchPlacer(int noiseSeed)
    {
        _noise.Seed = noiseSeed - 5;
        _noise.Frequency = (float)Frequency;
        _noise.FractalOctaves = 2;
    }

    /// <summary>Block id by column index (see ColumnGround).</summary>
    public IReadOnlyDictionary<int, BlockId> PlanPatches(ColumnGround ground)
    {
        Dictionary<int, BlockId> patches = [];
        for (int index = 0; index < ground.Biomes.Length; index++)
        {
            BiomeDefinition biome = ground.Biomes[index];
            if (biome.PatchBlock == null || ground.Heights[index] <= Terrain.WaterLevel)
                continue;
            Vector2I block = ground.ToBlock(index);
            if (_noise.GetNoise2D(block.X, block.Y) > biome.PatchThreshold)
            {
                patches[index] = biome.PatchBlock.Id;
            }
        }
        return patches;
    }

    public void Draw(ChunkCanvas canvas, int chunkStartY, ColumnGround ground, IReadOnlyDictionary<int, BlockId> patches)
    {
        foreach ((int index, BlockId blockId) in patches)
        {
            int localY = ground.Heights[index] - 1 - chunkStartY;
            if (localY == Mathf.Clamp(localY, -ChunkData.PadSize, ChunkData.ChunkSize))
            {
                Vector2I column = ColumnGround.ToLocal(index);
                canvas.ReplaceRock(new Vector3I(column.X, localY, column.Y), blockId);
            }
        }
    }
}
