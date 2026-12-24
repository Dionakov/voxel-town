using System;
using Godot;

namespace VoxelTown;

/// <summary>A place worth walking to. Subclasses draw it into a LandmarkPlan.</summary>
[Tool]
[GlobalClass]
public abstract partial class Landmark : Resource
{
    /// <summary>The world ends at World.WORLD_HEIGHT chunks: leaves room for the tallest landmark.</summary>
    public const int HighestGround = 112;

    [Export]
    public string Name { get; set; } = null!;
    /// <summary>Names of the biomes it can stand in.</summary>
    [Export]
    public string[] Biomes { get; set; } = [];
    /// <summary>Old roads join those, and there is an old chest.</summary>
    [Export]
    public bool IsBuiltByPeople { get; set; }
    /// <summary>What its old chest always holds, next to what any of them can hold.</summary>
    [Export]
    public Loot[] Treasures { get; set; } = [];
    /// <summary>How often it's picked, compared with the others that fit the biome.</summary>
    [Export]
    public double Weight { get; set; } = 1.0;
    /// <summary>Blocks from the center to the farthest block it may write.</summary>
    [Export(PropertyHint.Range, "1,24")]
    public int Reach { get; set; } = 8;
    /// <summary>The ground may rise this much across it.</summary>
    [Export]
    public int MaxGroundRise { get; set; } = 2;

    /// <summary>Whether its center belongs on a river bed instead of dry ground.</summary>
    public virtual bool StandsInWater() => false;

    /// <summary>Lets it move from the spot that was picked to a better one nearby.</summary>
    public virtual Vector2I FindCenter(Vector2I column, TerrainShape _shape) => column;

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
