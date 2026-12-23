using System;
using Godot;

namespace VoxelTown;

/// <summary>A small camp of snow houses around a frozen fire pit.</summary>
[Tool]
[GlobalClass]
public partial class Igloos : Landmark
{
    public static readonly BlockType Snow = GD.Load<BlockType>("res://blocks/data/snow.tres");
    public const double Radius = 3.4;

    [Export]
    public int IglooCount { get; set; } = 3;

    public override void Draw(LandmarkPlan plan, RandomNumberGenerator rng, TerrainShape shape)
    {
        double firstAngle = rng.Randf() * Math.Tau;
        for (int iglooIndex = 0; iglooIndex < IglooCount; iglooIndex++)
        {
            Vector2 direction = Vector2.FromAngle((float)(firstAngle + iglooIndex * Math.Tau / IglooCount));
            DrawIgloo(plan, (Vector2I)(direction * (Reach - 4)).RoundHalfAwayFromZero(), shape);
        }
        for (int x = -1; x < 2; x++)
        {
            for (int z = -1; z < 2; z++)
            {
                bool isPit = x == 0 && z == 0;
                plan.Put(new Vector3I(x, -1, z), BlockRegistry.StoneId);
                plan.Put(new Vector3I(x, 0, z), isPit ? BlockRegistry.LogId : BlockRegistry.AirId);
            }
        }
    }

    private void DrawIgloo(LandmarkPlan plan, Vector2I center, TerrainShape shape)
    {
        int ground = shape.GetSurfaceHeight(plan.Origin.X + center.X, plan.Origin.Z + center.Y) - plan.Origin.Y;
        int half = Mathf.CeilToInt(Radius);
        for (int z = -half; z < half + 1; z++)
        {
            for (int x = -half; x < half + 1; x++)
            {
                for (int y = 0; y < half + 1; y++)
                {
                    double fromCenter = new Vector3(x, y, z).Length();
                    if (fromCenter > Radius)
                        continue;
                    bool isWall = fromCenter > Radius - 1.1;
                    Vector3I spot = new Vector3I(center.X + x, ground + y, center.Y + z);
                    plan.Put(spot, isWall ? Snow.GetId() : BlockRegistry.AirId);
                    if (y == 0)
                    {
                        plan.PutSupport(spot, Snow.GetId(), shape);
                    }
                }
            }
        }
        // The door looks at the fire pit, along the longer axis.
        Vector2I toPit = -center;
        Vector2I door = Mathf.Abs(toPit.X) > Mathf.Abs(toPit.Y) ? new Vector2I(Mathf.Sign(toPit.X), 0) : new Vector2I(0, Mathf.Sign(toPit.Y));
        for (int distance = 2; distance < half + 1; distance++)
        {
            Vector2I spot = center + door * distance;
            plan.PutBox(new Vector3I(spot.X, ground, spot.Y), new Vector3I(spot.X, ground + 1, spot.Y), BlockRegistry.AirId);
        }
    }
}
