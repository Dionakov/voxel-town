using System;
using Godot;

namespace VoxelTown;

/// <summary>A pool with a green shore and palms, in the middle of the sand.</summary>
[Tool]
[GlobalClass]
public partial class Oasis : Landmark
{
    public static readonly BlockType PalmLeaves = GD.Load<BlockType>("res://blocks/data/palm_leaves.tres");
    public static readonly BlockType Reeds = GD.Load<BlockType>("res://blocks/data/reeds.tres");

    [Export]
    public double PoolRadius { get; set; } = 5.0;
    [Export]
    public int PalmCount { get; set; } = 5;

    public override void Draw(LandmarkPlan plan, RandomNumberGenerator rng, TerrainShape _shape)
    {
        for (int z = -Reach; z < Reach + 1; z++)
        {
            for (int x = -Reach; x < Reach + 1; x++)
            {
                double fromCenter = new Vector2(x, z).Length() + Mathf.Sin(Mathf.Atan2((double)z, x) * 3.0) * 0.9;
                if (fromCenter > PoolRadius + 3.2)
                    continue;
                plan.PutBox(new Vector3I(x, 0, z), new Vector3I(x, 4, z), BlockRegistry.AirId);
                plan.Put(new Vector3I(x, -4, z), BlockRegistry.DirtId);
                int depth = fromCenter > PoolRadius ? 0 : (fromCenter > PoolRadius - 1.5 ? 1 : 2);
                for (int y = -3; y < 0; y++)
                {
                    bool isWater = y >= -depth;
                    plan.Put(new Vector3I(x, y, z), isWater ? BlockRegistry.WaterId : (y == -1 ? BlockRegistry.GrassId : BlockRegistry.DirtId));
                }
                if (depth == 0 && rng.Randf() < 0.3)
                {
                    plan.Put(new Vector3I(x, 0, z), Reeds.GetId());
                }
            }
        }
        for (int palmIndex = 0; palmIndex < PalmCount; palmIndex++)
        {
            double angle = (palmIndex + (double)rng.RandfRange(-0.3f, 0.3f)) * Math.Tau / PalmCount;
            Vector2 foot = Vector2.FromAngle((float)angle) * (float)(PoolRadius + 1.8);
            DrawPalm(plan, new Vector3I(Rounding.RoundToInt(foot.X), 0, Rounding.RoundToInt(foot.Y)), rng.RandiRange(5, 8));
        }
    }

    private static void DrawPalm(LandmarkPlan plan, Vector3I foot, int height)
    {
        for (int y = 0; y < height; y++)
        {
            plan.Put(foot + new Vector3I(0, y, 0), BlockRegistry.LogId);
        }
        Vector3I top = foot + new Vector3I(0, height, 0);
        plan.Put(top, PalmLeaves.GetId());
        foreach (Vector3I direction in new Vector3I[] { Vector3I.Left, Vector3I.Right, Vector3I.Forward, Vector3I.Back })
        {
            plan.Put(top + direction, PalmLeaves.GetId());
            plan.Put(top + direction * 2, PalmLeaves.GetId());
            plan.Put(top + direction * 3 + Vector3I.Down, PalmLeaves.GetId());
        }
    }
}
