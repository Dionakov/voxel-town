using System;
using Godot;

namespace VoxelTown;

/// <summary>Thin towers of layered rock left standing by the wind, each with a wider cap.</summary>
[Tool]
[GlobalClass]
public partial class RockSpires : Landmark
{
    [Export]
    public int SpireCount { get; set; } = 7;
    [Export]
    public int MinHeight { get; set; } = 8;
    [Export]
    public int MaxHeight { get; set; } = 20;

    public override void Draw(LandmarkPlan plan, SeededRandom rng, TerrainShape shape)
    {
        for (int spireIndex = 0; spireIndex < SpireCount; spireIndex++)
        {
            Vector2 spot = Vector2.FromAngle((float)(rng.NextFraction() * Math.Tau)) * (Reach - 3) * (float)Mathf.Sqrt((double)rng.NextFraction());
            DrawSpire(plan, (Vector2I)spot.RoundHalfAwayFromZero(), rng.NextInt(MinHeight, MaxHeight), rng, shape);
        }
    }

    private static void DrawSpire(LandmarkPlan plan, Vector2I foot, int height, SeededRandom rng, TerrainShape shape)
    {
        for (int z = -2; z < 3; z++)
        {
            for (int x = -2; x < 3; x++)
            {
                Vector2I column = foot + new Vector2I(x, z);
                int ground = shape.GetSurfaceHeight(plan.Origin.X + column.X, plan.Origin.Z + column.Y) - plan.Origin.Y;
                for (int y = ground; y < height + 1; y++)
                {
                    double progress = y / (double)height;
                    double radius = progress < 0.88 ? Mathf.Lerp(2.6, 1.0, Mathf.Min(progress * 1.4, 1.0)) : 1.9;
                    if (new Vector2(x, z).Length() + rng.NextFraction() * 0.35 <= radius)
                    {
                        int worldY = plan.Origin.Y + y;
                        plan.Put(new Vector3I(column.X, y, column.Y), BlockRegistry.GetByKey(StrataBiome.Strata[Mathf.PosMod(worldY - StrataBiome.LowestStratum, StrataBiome.Strata.Length)]).Id);
                    }
                }
            }
        }
    }
}
