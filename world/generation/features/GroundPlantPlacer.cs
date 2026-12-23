using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Small plants on the biome's surface block, drawn last: where trees and nodes left
/// air above it.
/// </summary>
public class GroundPlantPlacer
{
    public const double BankPlantChance = 0.55;
    /// <summary>From a column's index in a ColumnPlan to those of the 4 columns around it.</summary>
    public static readonly int[] NeighborIndexOffsets = [-1, 1, -ChunkData.DataSize, ChunkData.DataSize];

    private int _seed;

    public GroundPlantPlacer(int noiseSeed)
    {
        _seed = noiseSeed;
    }

    /// <summary>Block id by column index (see ColumnPlan).</summary>
    public Dictionary<int, int> PlanPlants(ColumnPlan plan)
    {
        Dictionary<int, int> plants = [];
        for (int index = 0; index < plan.BiomeIds.Length; index++)
        {
            BiomeDefinition biome = BiomeRegistry.GetBiome(plan.BiomeIds[index]);
            bool isBank = biome.BankPlant != null && !biome.IsFrozen && IsNextToWater(plan, index);
            if (biome.GroundPlants.Count == 0 && !isBank)
                continue;
            Vector2I block = plan.ToBlock(index);
            double roll = Roll(block.X, block.Y);
            if (!isBank)
            {
                BlockType plant = PickGroundPlantOrNull(biome, roll);
                if (plant != null)
                {
                    plants[index] = plant.Id;
                }
            }
            else if (roll < BankPlantChance)
            {
                plants[index] = biome.BankPlant.Id;
            }
        }
        return plants;
    }

    /// <summary>roll: 0..1. Each plant takes a share of that range as wide as its chance; what's left is bare.</summary>
    internal static BlockType PickGroundPlantOrNull(BiomeDefinition biome, double roll)
    {
        foreach (BlockType plant in biome.GroundPlants.Keys)
        {
            roll -= biome.GroundPlants[plant];
            if (roll < 0.0)
                return plant;
        }
        return null;
    }

    /// <summary>False in the padding: only the chunk that owns a plant draws it.</summary>
    internal static bool IsNextToWater(ColumnPlan plan, int index)
    {
        int aboveWater = plan.Heights[index] - Terrain.WaterLevel;
        if (aboveWater < 0 || aboveWater > 1 || ColumnPlan.IsPadding(index))
            return false;
        return NeighborIndexOffsets.Any(toNeighbor =>
        {
            int neighborHeight = plan.Heights[index + toNeighbor];
            return neighborHeight <= Terrain.WaterLevel && neighborHeight < plan.Heights[index];
        });
    }

    public void Draw(ChunkCanvas canvas, int chunkStartY, ColumnPlan plan)
    {
        foreach (int index in plan.GroundPlants.Keys)
        {
            int localY = plan.Heights[index] - chunkStartY;
            if (localY != Mathf.Clamp(localY, 0, ChunkData.ChunkSize))
                continue;
            Vector2I column = ColumnPlan.ToLocal(index);
            Vector3I spot = new Vector3I(column.X, localY, column.Y);
            BiomeDefinition biome = BiomeRegistry.GetBiome(plan.BiomeIds[index]);
            int groundId = canvas.GetBlock(spot + Vector3I.Down);
            bool isSurface = groundId == biome.SurfaceBlock.Id;
            bool isShore = plan.Heights[index] <= Terrain.WaterLevel && groundId == biome.ShoreBlock.Id;
            if (isSurface || isShore)
            {
                canvas.PutOverAir(spot, plan.GroundPlants[index]);
            }
        }
    }

    /// <summary>0..1, fixed per column and seed.</summary>
    private double Roll(int blockX, int blockZ) =>
        HashRandom.GetFraction((uint)GD.Hash(new Vector4I(blockX, blockZ, _seed, 0x9a55)));
}
