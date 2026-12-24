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
    /// <summary>How to get from the index of a column in ColumnGround to those of the 4 columns around it.</summary>
    public static readonly int[] NeighborIndexOffsets = [-1, 1, -ChunkData.DataSize, ChunkData.DataSize];

    private readonly int _seed;

    public GroundPlantPlacer(int noiseSeed)
    {
        _seed = noiseSeed;
    }

    /// <summary>Block id by column index (see ColumnGround).</summary>
    public IReadOnlyDictionary<int, BlockId> PlanPlants(ColumnGround ground)
    {
        Dictionary<int, BlockId> plants = [];
        for (int index = 0; index < ground.Biomes.Length; index++)
        {
            BiomeDefinition biome = ground.Biomes[index];
            BlockType? bankPlant = !biome.IsFrozen && IsNextToWater(ground, index) ? biome.BankPlant : null;
            if (biome.GroundPlants.Count == 0 && bankPlant == null)
                continue;
            Vector2I block = ground.ToBlock(index);
            double roll = Roll(block.X, block.Y);
            if (bankPlant == null)
            {
                BlockType? plant = PickGroundPlantOrNull(biome, roll);
                if (plant != null)
                {
                    plants[index] = plant.Id;
                }
            }
            else if (roll < BankPlantChance)
            {
                plants[index] = bankPlant.Id;
            }
        }
        return plants;
    }

    /// <summary>roll: 0..1. Each plant takes a share of that range as wide as its chance; what's left is bare.</summary>
    internal static BlockType? PickGroundPlantOrNull(BiomeDefinition biome, double roll)
    {
        foreach (BlockType plant in biome.GroundPlants.Keys)
        {
            roll -= biome.GroundPlants[plant];
            if (roll < 0.0)
                return plant;
        }
        return null;
    }

    /// <summary>
    /// Whether there is water beside the column. Always false in the padding, because only the
    /// chunk that owns a plant draws it.
    /// </summary>
    internal static bool IsNextToWater(ColumnGround ground, int index)
    {
        int aboveWater = ground.Heights[index] - Terrain.WaterLevel;
        if (aboveWater < 0 || aboveWater > 1 || ColumnGround.IsPadding(index))
            return false;
        return NeighborIndexOffsets.Any(toNeighbor =>
        {
            int neighborHeight = ground.Heights[index + toNeighbor];
            return neighborHeight <= Terrain.WaterLevel && neighborHeight < ground.Heights[index];
        });
    }

    public void Draw(ChunkCanvas canvas, int chunkStartY, ColumnGround ground, IReadOnlyDictionary<int, BlockId> plants)
    {
        foreach ((int index, BlockId blockId) in plants)
        {
            int localY = ground.Heights[index] - chunkStartY;
            if (localY != Mathf.Clamp(localY, 0, ChunkData.ChunkSize))
                continue;
            Vector2I column = ColumnGround.ToLocal(index);
            Vector3I spot = new Vector3I(column.X, localY, column.Y);
            BiomeDefinition biome = ground.Biomes[index];
            BlockId groundId = canvas.GetBlock(spot + Vector3I.Down);
            bool isSurface = groundId == biome.SurfaceBlock.Id;
            bool isShore = ground.Heights[index] <= Terrain.WaterLevel && groundId == biome.ShoreBlock.Id;
            if (isSurface || isShore)
            {
                canvas.PutOverAir(spot, blockId);
            }
        }
    }

    /// <summary>0..1, fixed per column and seed.</summary>
    private double Roll(int blockX, int blockZ) =>
        HashRandom.GetFraction((uint)GD.Hash(new Vector4I(blockX, blockZ, _seed, 0x9a55)));
}
