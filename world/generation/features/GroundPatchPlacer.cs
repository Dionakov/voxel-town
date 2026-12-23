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

    /// <summary>Block id by column index (see ColumnPlan).</summary>
    public Dictionary<int, int> PlanPatches(ColumnPlan plan)
    {
        Dictionary<int, int> patches = [];
        for (int index = 0; index < plan.BiomeIds.Length; index++)
        {
            BiomeDefinition biome = BiomeRegistry.GetBiome(plan.BiomeIds[index]);
            if (biome.PatchBlock == null || plan.Heights[index] <= Terrain.WaterLevel)
                continue;
            Vector2I block = plan.ToBlock(index);
            if (_noise.GetNoise2D(block.X, block.Y) > biome.PatchThreshold)
            {
                patches[index] = biome.PatchBlock.Id;
            }
        }
        return patches;
    }

    public void Draw(ChunkCanvas canvas, int chunkStartY, ColumnPlan plan)
    {
        foreach (int index in plan.GroundPatches.Keys)
        {
            int localY = plan.Heights[index] - 1 - chunkStartY;
            if (localY == Mathf.Clamp(localY, -ChunkData.PadSize, ChunkData.ChunkSize))
            {
                Vector2I column = ColumnPlan.ToLocal(index);
                canvas.ReplaceRock(new Vector3I(column.X, localY, column.Y), plan.GroundPatches[index]);
            }
        }
    }
}
