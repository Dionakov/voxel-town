using System;
using Godot;

namespace VoxelTown;

/// <summary>A cluster of leaning ice needles.</summary>
[Tool]
[GlobalClass]
public partial class IceSpikes : Landmark
{
    [Export]
    public int SpikeCount { get; set; } = 9;
    [Export]
    public int MaxHeight { get; set; } = 16;

    public override void Draw(LandmarkPlan plan, SeededRandom rng, TerrainShape shape)
    {
        for (int spikeIndex = 0; spikeIndex < SpikeCount; spikeIndex++)
        {
            double fromCenter = spikeIndex == 0 ? 0.0 : rng.NextFloat(3.0f, (float)(Reach - 4.0));
            Vector2 foot = Vector2.FromAngle((float)(rng.NextFraction() * Math.Tau)) * (float)fromCenter;
            double height = MaxHeight * (1.0 - fromCenter / Reach) * rng.NextFloat(0.7f, 1.0f) + 2.0;
            Vector2 lean = Vector2.FromAngle((float)(rng.NextFraction() * Math.Tau)) * 0.15f;
            double baseRadius = height / 7.0 + 0.4;
            for (int y = 0; y < Mathf.CeilToInt(height); y++)
            {
                double radius = baseRadius * (1.0 - y / height);
                Vector2 middle = foot + lean * y;
                for (int z = Mathf.FloorToInt(middle.Y - radius); z < Mathf.CeilToInt(middle.Y + radius) + 1; z++)
                {
                    for (int x = Mathf.FloorToInt(middle.X - radius); x < Mathf.CeilToInt(middle.X + radius) + 1; x++)
                    {
                        if (new Vector2(x, z).DistanceTo(middle) <= Mathf.Max(radius, 0.6))
                        {
                            if (y == 0)
                            {
                                plan.PutSupport(new Vector3I(x, 0, z), BlockRegistry.IceId, shape);
                            }
                            plan.Put(new Vector3I(x, y, z), BlockRegistry.IceId);
                        }
                    }
                }
            }
        }
    }
}
