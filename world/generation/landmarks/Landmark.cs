using System;
using Godot;

namespace VoxelTown;

/// <summary>A special place for the player to discover. Each subclass draws its blocks into a LandmarkPlan.</summary>
[Tool]
[GlobalClass]
public abstract partial class Landmark : Resource
{
    /// <summary>The world ends at World.WORLD_HEIGHT chunks: leaves room for the tallest landmark.</summary>
    protected const int HighestGround = 112;

    [Export]
    public string Name { get; set; } = null!;
    /// <summary>Names of the biomes it can stand in.</summary>
    [Export]
    public string[] Biomes { get; set; } = [];
    /// <summary>Whether people built it. If so, it has an old chest and old roads can lead to it.</summary>
    [Export]
    public bool IsBuiltByPeople { get; set; }
    /// <summary>
    /// What the old chest of this landmark always contains, in addition to the loot that any old chest can contain.
    /// </summary>
    [Export]
    public Loot[] Treasures { get; set; } = [];
    /// <summary>How likely this landmark is, compared with the others that fit the biome.</summary>
    [Export]
    public double Weight { get; set; } = 1.0;
    /// <summary>Blocks from the center to the farthest block it may write.</summary>
    [Export(PropertyHint.Range, "1,24")]
    public int Reach { get; set; } = 8;
    /// <summary>How much higher than its lowest point the ground below the landmark can be, in blocks.</summary>
    [Export]
    public int MaxGroundRise { get; set; } = 2;

    /// <summary>Whether its center belongs on a river bed instead of dry ground.</summary>
    public virtual bool StandsInWater() => false;

    /// <summary>Returns a better center near the chosen column, for landmarks that need a special place.</summary>
    public virtual Vector2I FindCenter(Vector2I column, TerrainShape shape) => column;

    public virtual bool Fits(Vector2I column, TerrainShape shape)
    {
        int centerHeight = shape.GetSurfaceHeight(column.X, column.Y);
        int lowest = centerHeight;
        int highest = centerHeight;
        for (int step = 0; step < 8; step++)
        {
            Vector2I edge = column + (Vector2I)(Vector2.FromAngle((float)(step * Math.Tau / 8.0)) * Reach * 0.8f).RoundHalfAwayFromZero();
            int height = shape.GetSurfaceHeight(edge.X, edge.Y);
            lowest = Mathf.Min(lowest, height);
            highest = Mathf.Max(highest, height);
        }
        return lowest > Terrain.WaterLevel && highest <= HighestGround && highest - lowest <= MaxGroundRise;
    }

    public abstract void Draw(LandmarkPlan plan, SeededRandom rng, TerrainShape shape);
}
