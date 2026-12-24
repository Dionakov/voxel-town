using System.Collections.Generic;
using System.Linq;
using System;
using Godot;

namespace VoxelTown;

/// <summary>
/// Where the biomes are and how high the ground is, for any column of the world.
/// A column's surface height is the y of its first air block.
///
/// Biomes sit on a grid: the landform (mountains, hills, plains, lowlands) changes every ~100
/// blocks, the climate (frozen, cool, mild, warm, hot) much more slowly. Each biome claims cells.
/// </summary>
public class TerrainShape
{
    private const int StartSalt = 0x57a4;

    /// <summary>
    /// Own copies of the noises: setting this generator's seed must not change the shared
    /// resources, or two generators (game, terrain lab, tests) would overwrite each other's seed.
    /// </summary>
    private readonly FastNoiseLite _landformNoise;
    private readonly FastNoiseLite _climateNoise;
    /// <summary>Indexed by biome id. Null for the ids no biome has.</summary>
    private readonly FastNoiseLite?[] _heightNoises = [];
    private readonly int _biomeCount;
    private readonly BiomeDefinition[] _biomesByCell = [];
    private readonly RiverCarver _rivers;
    private readonly LakeCarver _lakes;
    private readonly RavineCarver _ravines;

    public TerrainShape(int noiseSeed, BiomeCatalog biomes)
    {
        _biomeCount = biomes.All.Count;
        _biomesByCell = biomes.BuildGrid(Terrain.LandformCount, Terrain.ClimateCount);
        _landformNoise = (FastNoiseLite)GD.Load<FastNoiseLite>("res://world/generation/biome_noise.tres").Duplicate();
        _landformNoise.Seed = noiseSeed;
        _climateNoise = (FastNoiseLite)GD.Load<FastNoiseLite>("res://world/generation/climate_noise.tres").Duplicate();
        _climateNoise.Seed = noiseSeed - 1;
        _heightNoises = new FastNoiseLite?[biomes.All[^1].Id + 1];
        foreach (BiomeDefinition biome in biomes.All)
        {
            FastNoiseLite heightNoise = (FastNoiseLite)biome.HeightNoise.Duplicate();
            heightNoise.Seed = noiseSeed + 1 + biome.Id;
            _heightNoises[biome.Id] = heightNoise;
        }
        _rivers = new RiverCarver(noiseSeed);
        _lakes = new LakeCarver(noiseSeed);
        _ravines = new RavineCarver(noiseSeed);
        MoveToAGoodStart(noiseSeed);
    }

    public readonly record struct Column(int SurfaceHeight, BiomeDefinition Biome);

    /// <summary>Computes the height and the biome together, because both need the same slow noises.</summary>
    public Column Sample(int blockX, int blockZ)
    {
        double landform = GetLandform(blockX, blockZ);
        double climate = GetClimate(blockX, blockZ);
        double height = _rivers.Carve(GetHeight(landform, climate, blockX, blockZ), blockX, blockZ);
        height = _lakes.Carve(height, blockX, blockZ);
        height = _ravines.Carve(height, blockX, blockZ);
        return new Column(Rounding.RoundToInt(height), GetBiome(landform, climate, blockX, blockZ));
    }

    public BiomeDefinition GetBiome(int blockX, int blockZ) =>
        GetBiome(GetLandform(blockX, blockZ), GetClimate(blockX, blockZ), blockX, blockZ);

    public int GetSurfaceHeight(int blockX, int blockZ) => Sample(blockX, blockZ).SurfaceHeight;

    /// <summary>
    /// Whether a ravine crosses this column. It is fast because it ignores the height of the ground, so it can also
    /// be true for low ground without a ravine.
    /// </summary>
    public bool IsInRavine(int blockX, int blockZ) => _ravines.IsOpenAt(blockX, blockZ);

    /// <summary>From 0 to LandformCount - 1. The integer part selects the rows, and the fraction blends them.</summary>
    private double GetLandform(int blockX, int blockZ)
    {
        double stretchedNoise = Mathf.Clamp(_landformNoise.GetNoise2D(blockX, blockZ) * Terrain.LandformNoiseStretch, -1.0, 1.0);
        return (stretchedNoise + 1.0) / 2.0 * (Terrain.LandformCount - 1);
    }

    private double GetClimate(int blockX, int blockZ)
    {
        double stretchedNoise = Mathf.Clamp(_climateNoise.GetNoise2D(blockX, blockZ) * Terrain.ClimateNoiseStretch, -1.0, 1.0);
        return (stretchedNoise + 1.0) / 2.0 * (Terrain.ClimateCount - 1);
    }

    /// <summary>
    /// The biome of the nearest cell. The jitter moves each column a little, always in the same random way. Near a
    /// border, some columns therefore belong to the other biome.
    /// </summary>
    private BiomeDefinition GetBiome(double landform, double climate, int blockX, int blockZ)
    {
        long columnHash = (uint)GD.Hash(new Vector2I(blockX, blockZ));
        double landformJitter = (HashRandom.GetByteFraction(columnHash, 0) - 0.5) * Terrain.LandformJitter;
        double climateJitter = (HashRandom.GetByteFraction(columnHash, 1) - 0.5) * Terrain.ClimateJitter;
        int row = Mathf.Clamp(Rounding.RoundToInt(landform + landformJitter), 0, Terrain.LandformCount - 1);
        int cellColumn = Mathf.Clamp(Rounding.RoundToInt(climate + climateJitter), 0, Terrain.ClimateCount - 1);
        return _biomesByCell[row * Terrain.ClimateCount + cellColumn];
    }

    /// <summary>Blends the heights of the 4 cells around. Far from a border, only one of them counts.</summary>
    private double GetHeight(double landform, double climate, int blockX, int blockZ)
    {
        double weight = Mathf.SmoothStep(Terrain.BlendStart, Terrain.BlendEnd, landform - Mathf.Floor(landform));
        if (weight == 0.0)
            return GetRowHeight(Mathf.FloorToInt(landform), landform, climate, blockX, blockZ);
        if (weight == 1.0)
            return GetRowHeight(Mathf.CeilToInt(landform), landform, climate, blockX, blockZ);
        return Mathf.Lerp(GetRowHeight(Mathf.FloorToInt(landform), landform, climate, blockX, blockZ), GetRowHeight(Mathf.CeilToInt(landform), landform, climate, blockX, blockZ), weight);
    }

    private double GetRowHeight(int row, double landform, double climate, int blockX, int blockZ)
    {
        BiomeDefinition colder = _biomesByCell[row * Terrain.ClimateCount + Mathf.FloorToInt(climate)];
        BiomeDefinition warmer = _biomesByCell[row * Terrain.ClimateCount + Mathf.CeilToInt(climate)];
        double weight = Mathf.SmoothStep(Terrain.BlendStart, Terrain.BlendEnd, climate - Mathf.Floor(climate));
        if (weight == 0.0 || colder == warmer)
            return GetBiomeHeight(colder, landform, blockX, blockZ);
        if (weight == 1.0)
            return GetBiomeHeight(warmer, landform, blockX, blockZ);
        return Mathf.Lerp(GetBiomeHeight(colder, landform, blockX, blockZ), GetBiomeHeight(warmer, landform, blockX, blockZ), weight);
    }

    private double GetBiomeHeight(BiomeDefinition biome, double landform, int blockX, int blockZ) =>
        biome.GetHeight(_heightNoises[biome.Id]!.GetNoise2D(blockX, blockZ), landform);

    /// <summary>
    /// Noises are 0 at their origin for every seed, so every world used to start on the same border
    /// between the middle biomes. Shifts the noises until the world center is a good place to settle.
    /// </summary>
    private void MoveToAGoodStart(int noiseSeed)
    {
        SeededRandom rng = new((uint)GD.Hash(new Vector2I(noiseSeed, StartSalt)));
        for (int startIndex = 0; startIndex < Terrain.StartsTried; startIndex++)
        {
            Vector3 shift = new Vector3(
                (float)Rounding.Round((double)rng.NextFloat((float)-Terrain.StartTryDistance, (float)Terrain.StartTryDistance)),
                (float)Rounding.Round((double)rng.NextFloat((float)-Terrain.StartTryDistance, (float)Terrain.StartTryDistance)),
                0.0f);
            _landformNoise.Offset = shift;
            _climateNoise.Offset = shift;
            _rivers.MoveNoise(shift);
            _lakes.MoveNoise(shift);
            _ravines.MoveNoise(shift);
            foreach (FastNoiseLite heightNoise in _heightNoises.OfType<FastNoiseLite>())
            {
                heightNoise.Offset = shift;
            }
            if (IsCenterAGoodStart())
                return;
        }
        GD.PushWarning($"No good start found for seed {noiseSeed}");
    }

    private bool IsCenterAGoodStart()
    {
        if (!IsGoodDryGround(0, 0))
            return false;
        HashSet<BiomeDefinition> nearbyBiomes = [];
        for (int step = 0; step < 8; step++)
        {
            Vector2 direction = Vector2.FromAngle((float)(step * Math.Tau / 8.0));
            Vector2I close = (Vector2I)(direction * Terrain.StartClearRadius);
            if (!IsGoodDryGround(close.X, close.Y))
                return false;
            Vector2I far = (Vector2I)(direction * Terrain.StartVarietyRadius);
            nearbyBiomes.Add(GetBiome(far.X, far.Y));
        }
        bool hasWoodNearby = nearbyBiomes.Any(biome => biome.TreeDensity >= Terrain.WoodedTreeDensity);
        bool hasVarietyNearby = nearbyBiomes.Count >= Mathf.Min(Terrain.MinBiomesNearStart, _biomeCount);
        return hasWoodNearby && hasVarietyNearby;
    }

    private bool IsGoodDryGround(int blockX, int blockZ) =>
        GetBiome(blockX, blockZ).IsGoodStart && GetSurfaceHeight(blockX, blockZ) > Terrain.WaterLevel;
}
