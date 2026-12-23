using System;
using Godot;

namespace VoxelTown;

/// <summary>A ring of mushrooms as tall as trees.</summary>
[Tool]
[GlobalClass]
public partial class GiantMushrooms : Landmark
{
    public static readonly BlockType Cap = GD.Load<BlockType>("res://blocks/data/mushroom_cap.tres");
    public static readonly BlockType Stem = GD.Load<BlockType>("res://blocks/data/mushroom_stem.tres");

    [Export]
    public int MinCount { get; set; } = 4;
    [Export]
    public int MaxCount { get; set; } = 6;
    [Export]
    public int MinHeight { get; set; } = 4;
    [Export]
    public int MaxHeight { get; set; } = 10;

    public override void Draw(LandmarkPlan plan, RandomNumberGenerator rng, TerrainShape shape)
    {
        int count = rng.RandiRange(MinCount, MaxCount);
        for (int index = 0; index < count; index++)
        {
            double angle = (index + (double)rng.RandfRange(-0.2f, 0.2f)) * Math.Tau / count;
            Vector2I @base = (Vector2I)(Vector2.FromAngle((float)angle) * rng.RandfRange(4.5f, 8.0f)).RoundHalfAwayFromZero();
            DrawMushroom(plan, @base, rng.RandiRange(MinHeight, MaxHeight), shape);
        }
    }

    private void DrawMushroom(LandmarkPlan plan, Vector2I @base, int height, TerrainShape shape)
    {
        int ground = shape.GetSurfaceHeight(plan.Origin.X + @base.X, plan.Origin.Z + @base.Y) - plan.Origin.Y;
        int top = ground + height;
        plan.PutBox(new Vector3I(@base.X, ground, @base.Y), new Vector3I(@base.X, top - 1, @base.Y), Stem.GetId());
        int capRadius = 2 + height / 5;
        for (int z = -capRadius; z < capRadius + 1; z++)
        {
            for (int x = -capRadius; x < capRadius + 1; x++)
            {
                double fromStem = new Vector2(x, z).Length();
                if (fromStem > capRadius + 0.3)
                    continue;
                bool isRim = fromStem > capRadius - 0.8;
                plan.Put(new Vector3I(@base.X + x, isRim ? top - 1 : top, @base.Y + z), Cap.GetId());
            }
        }
    }
}
