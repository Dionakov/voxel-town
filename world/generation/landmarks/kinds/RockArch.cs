using System;
using Godot;

namespace VoxelTown;

/// <summary>A natural bridge of rock, wide enough to walk under.</summary>
[Tool]
[GlobalClass]
public partial class RockArch : Landmark
{
    [Export]
    public BlockType Rock { get; set; } = null!;
    [Export]
    public double HalfSpan { get; set; } = 9.0;
    [Export]
    public double Height { get; set; } = 10.0;
    [Export]
    public double Thickness { get; set; } = 2.2;

    public override void Draw(LandmarkPlan plan, SeededRandom rng, TerrainShape shape)
    {
        Vector2 direction = Vector2.FromAngle((float)(rng.NextFraction() * Math.Tau));
        int sections = 28;
        for (int section = 0; section < sections + 1; section++)
        {
            double along = section / (double)sections * Math.PI;
            Vector3 middle = new Vector3((float)(direction.X * Mathf.Cos(along) * HalfSpan), (float)(Mathf.Sin(along) * Height - 1.0), (float)(direction.Y * Mathf.Cos(along) * HalfSpan));
            // Thicker at the feet.
            double radius = Thickness * Mathf.Lerp(1.5, 0.85, Mathf.Sin(along)) + rng.NextFloat(-0.3f, 0.3f);
            DrawBall(plan, middle, radius, shape);
        }
    }

    private void DrawBall(LandmarkPlan plan, Vector3 middle, double radius, TerrainShape shape)
    {
        Vector3I first = (Vector3I)(middle - Vector3.One * (float)radius).Ceil();
        Vector3I last = (Vector3I)(middle + Vector3.One * (float)radius).Floor();
        for (int z = first.Z; z < last.Z + 1; z++)
        {
            for (int x = first.X; x < last.X + 1; x++)
            {
                for (int y = first.Y; y < last.Y + 1; y++)
                {
                    if (new Vector3(x, y, z).DistanceTo(middle) <= radius)
                    {
                        plan.Put(new Vector3I(x, y, z), Rock.Id);
                        if (y <= 0)
                        {
                            plan.PutSupport(new Vector3I(x, y, z), Rock.Id, shape);
                        }
                    }
                }
            }
        }
    }
}
