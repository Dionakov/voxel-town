using System;
using Godot;

namespace VoxelTown;

/// <summary>Pointed towers of hard earth, taller than a house.</summary>
[Tool]
[GlobalClass]
public partial class TermiteMounds : Landmark
{
    public static readonly BlockType Earth = GD.Load<BlockType>("res://blocks/data/terracotta.tres");

    [Export]
    public int MoundCount { get; set; } = 6;
    [Export]
    public int MinHeight { get; set; } = 3;
    [Export]
    public int MaxHeight { get; set; } = 9;

    public override void Draw(LandmarkPlan plan, RandomNumberGenerator rng, TerrainShape shape)
    {
        for (int moundIndex = 0; moundIndex < MoundCount; moundIndex++)
        {
            Vector2 spot = Vector2.FromAngle((float)((moundIndex + rng.Randf() * 0.6) * Math.Tau / MoundCount)) * rng.RandfRange(2.0f, (float)(Reach - 3.0));
            DrawMound(plan, (Vector2I)spot.RoundHalfAwayFromZero(), rng.RandiRange(MinHeight, MaxHeight), rng, shape);
        }
    }

    private void DrawMound(LandmarkPlan plan, Vector2I foot, int height, RandomNumberGenerator rng, TerrainShape shape)
    {
        for (int x = -2; x < 3; x++)
        {
            for (int z = -2; z < 3; z++)
            {
                Vector2I column = foot + new Vector2I(x, z);
                int ground = shape.GetSurfaceHeight(plan.Origin.X + column.X, plan.Origin.Z + column.Y) - plan.Origin.Y;
                double fromMiddle = new Vector2(x, z).Length();
                int top = Rounding.RoundToInt(height * (1.0 - fromMiddle / 2.4) + rng.RandfRange(-0.7f, 0.7f));
                if (top > 0)
                {
                    plan.PutBox(new Vector3I(column.X, ground, column.Y), new Vector3I(column.X, ground + top - 1, column.Y), Earth.GetId());
                }
            }
        }
    }
}
