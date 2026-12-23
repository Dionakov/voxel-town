using Godot;

namespace VoxelTown;

/// <summary>
/// The numbers that shape the terrain: change them here. What stands on it (trees, nodes,
/// landmarks) keeps its own.
/// </summary>
public static class Terrain
{
    // Heights: the y of the first air block. Fractions are rounded once everything is carved.

    public const int MinSurfaceHeight = 57;
    public const int MaxSurfaceHeight = 128;
    public const int WaterLevel = 63;
    public const double RiverBedHeight = 57.0;
    public const double RiverBankHeight = 63.6;
    public const double LakeBedHeight = 57.0;
    public const double LakeIslandHeight = 67.0;
    public const double RavineFloorHeight = 66.0;
    public const double RavineMaxDepth = 28.0;
    /// <summary>Lower ground stays whole: the crack would be too shallow to matter.</summary>
    public const double RavineLowestGround = 73.0;
    public const double RavineFullDepthGround = 78.0;

    // Biomes

    public const int LandformCount = 4;
    public const int ClimateCount = 5;
    /// <summary>
    /// A noise rarely goes near -1 or 1, where the first and last biomes are: stretching it gives them
    /// a fair share, and a core (clamped to the end) where they're fully themselves.
    /// </summary>
    public const double LandformNoiseStretch = 1.4;
    public const double ClimateNoiseStretch = 1.9;
    /// <summary>Mixes the blocks of two biomes along their border, instead of a clean line.</summary>
    public const double LandformJitter = 0.06;
    public const double ClimateJitter = 0.03;
    /// <summary>
    /// The heights of two neighboring cells blend between these points on the way from one to the next.
    /// The border is halfway, at 0.5. A wider blend makes gentler slopes, a narrower one makes cliffs.
    /// </summary>
    public const double BlendStart = 0.4;
    public const double BlendEnd = 0.6;

    // The world center

    public const int StartsTried = 4000;
    public const double StartTryDistance = 100_000.0;
    /// <summary>The world center is at least this far from any other biome, but another one is within reach.</summary>
    public const int StartClearRadius = 24;
    public const int StartVarietyRadius = 160;
    public const int MinBiomesNearStart = 3;
    /// <summary>Wood is the first thing the player needs.</summary>
    public const double WoodedTreeDensity = 0.5;

    // Rivers. Widths are in noise units, about 1 per 200 blocks.

    public const double RiverHalfWidth = 0.035;
    public const double RiverValleyHalfWidth = 0.09;
    /// <summary>Higher ground gets a wider valley, or its walls would be cliffs.</summary>
    public const double RiverValleyWideningPerBlock = 0.0035;
    /// <summary>The lower, the more clay under water.</summary>
    public const double ClayNoiseThreshold = 0.3;

    // Lakes. In noise units: the ground starts to slope down, reaches the bed, then rises to an island.

    public const double LakeShoreStart = 0.37;
    public const double LakeShoreEnd = 0.47;
    public const double LakeIslandStart = 0.58;
    public const double LakeIslandEnd = 0.66;

    // Ravines. In noise units.

    /// <summary>The flat floor, then the walls.</summary>
    public const double RavineFloorHalfWidth = 0.026;
    public const double RavineTopHalfWidth = 0.045;
    /// <summary>Along the crack, a slower noise decides where it opens. The ends are ramps.</summary>
    public const double RavineOpeningStart = 0.05;
    public const double RavineOpeningEnd = 0.22;
}
