using System;
using Godot;

namespace VoxelTown;

/// <summary>
/// Puts a red canyon within reach of the world center, because copper only exists in such land and the nearest one can
/// otherwise be 1,500 blocks away. It pulls the landform and the climate towards those of the canyon, so the biomes in
/// between follow by themselves.
/// </summary>
public class StartCanyon
{
    public const string BiomeName = "Red canyon";
    private const int Salt = 0x3c0b;

    private readonly double _landform;
    private readonly double _climate;

    public Vector2 Center { get; }

    public StartCanyon(int noiseSeed, BiomeDefinition canyon)
    {
        SeededRandom rng = new((uint)GD.Hash(new Vector2I(noiseSeed, Salt)));
        Center = Vector2.FromAngle(rng.NextFloat(0.0f, (float)Math.Tau)) * (float)Terrain.StartCanyonDistance;
        _landform = canyon.Landform;
        _climate = canyon.Climates[0];
    }

    public double PullLandform(double landform, int blockX, int blockZ) => Mathf.Lerp(landform, _landform, GetPull(blockX, blockZ));

    public double PullClimate(double climate, int blockX, int blockZ) => Mathf.Lerp(climate, _climate, GetPull(blockX, blockZ));

    /// <summary>1 in the core of the canyon, 0 beyond its edge.</summary>
    private double GetPull(int blockX, int blockZ) =>
        1.0 - Mathf.SmoothStep(Terrain.StartCanyonCoreRadius, Terrain.StartCanyonEdgeRadius, Center.DistanceTo(new Vector2(blockX, blockZ)));
}
