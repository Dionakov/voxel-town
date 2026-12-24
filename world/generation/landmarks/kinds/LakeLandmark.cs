using System;
using Godot;

namespace VoxelTown;

/// <summary>A landmark that stands on the bed of a lake.</summary>
[Tool]
[GlobalClass]
public abstract partial class LakeLandmark : Landmark
{
    /// <summary>There must be water everywhere within this distance of the center, in blocks.</summary>
    [Export]
    public int ClearRadius { get; set; } = 13;

    public override bool StandsInWater() => true;

    public override bool Fits(Vector2I column, TerrainShape shape)
    {
        if (shape.GetBiome(column.X, column.Y).IsFrozen)
            return false;
        for (int step = 0; step < 8; step++)
        {
            Vector2I edge = column + (Vector2I)(Vector2.FromAngle((float)(step * Math.Tau / 8.0)) * ClearRadius).RoundHalfAwayFromZero();
            if (shape.GetSurfaceHeight(edge.X, edge.Y) >= Terrain.WaterLevel - 1)
                return false;
        }
        return true;
    }
}
