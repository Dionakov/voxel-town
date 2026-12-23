using System;
using Godot;

namespace VoxelTown;

/// <summary>A crater of burnt rock with a rich ore node in the middle, among glowing crystals.</summary>
[Tool]
[GlobalClass]
public partial class FallenStar : Landmark
{
    public static readonly BlockType Burnt = GD.Load<BlockType>("res://blocks/data/basalt.tres");
    public static readonly BlockType Scorched = GD.Load<BlockType>("res://blocks/data/dark_stone.tres");
    public static readonly BlockType Embers = GD.Load<BlockType>("res://blocks/data/magma.tres");
    public static readonly BlockType Crystal = GD.Load<BlockType>("res://blocks/data/glow_crystal.tres");
    public const double EmberChance = 0.06;
    public const int CrystalCount = 5;

    [Export]
    public double Radius { get; set; } = 8.5;
    [Export]
    public int Depth { get; set; } = 5;
    [Export]
    public double RimHeight { get; set; } = 1.6;

    public override void Draw(LandmarkPlan plan, RandomNumberGenerator rng, TerrainShape shape)
    {
        for (int z = -Reach; z < Reach + 1; z++)
        {
            for (int x = -Reach; x < Reach + 1; x++)
            {
                double fromCenter = (double)new Vector2(x, z).Length() + rng.RandfRange(-0.4f, 0.4f);
                int ground = shape.GetSurfaceHeight(plan.Origin.X + x, plan.Origin.Z + z) - plan.Origin.Y;
                if (fromCenter < Radius)
                {
                    double middleToRim = fromCenter / Radius;
                    // Squared for a rounded crater, a parabola from rim to rim, instead of a cone.
                    int top = Rounding.RoundToInt(Mathf.Lerp(-Depth, ground + RimHeight, Math.Pow(middleToRim, 2)));
                    BlockType block = rng.Randf() < EmberChance ? Embers : Burnt;
                    plan.PutBox(new Vector3I(x, top, z), new Vector3I(x, Mathf.Max(ground, top), z), BlockRegistry.AirId);
                    plan.PutBox(new Vector3I(x, Mathf.Min(top, ground) - 2, z), new Vector3I(x, top - 1, z), block.GetId());
                }
                else if (fromCenter < Reach)
                {
                    double outside = (fromCenter - Radius) / (Reach - Radius);
                    int top = ground + Rounding.RoundToInt(RimHeight * (1.0 - outside * 2.0));
                    if (outside < 0.5 || rng.Randf() > outside)
                    {
                        plan.PutBox(new Vector3I(x, ground - 1, z), new Vector3I(x, Mathf.Max(top, ground) - 1, z), Scorched.GetId());
                    }
                }
            }
        }
        double firstAngle = rng.Randf() * Math.Tau;
        for (int index = 0; index < CrystalCount; index++)
        {
            Vector2I spot = (Vector2I)(Vector2.FromAngle((float)(firstAngle + index * Math.Tau / CrystalCount)) * 3.2f).RoundHalfAwayFromZero();
            plan.PutBox(new Vector3I(spot.X, -Depth - 1, spot.Y), new Vector3I(spot.X, -Depth + rng.RandiRange(0, 2), spot.Y), Crystal.GetId());
        }
        plan.NodeAnchors.Add(plan.Origin + new Vector3I(0, -Depth - 1, 0));
    }
}
