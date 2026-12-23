using System;
using Godot;

namespace VoxelTown;

/// <summary>Ruined houses around a well, joined by worn paths: a flat place where people once settled.</summary>
[Tool]
[GlobalClass]
public partial class LostVillage : Landmark
{
    public static readonly BlockType Path = GD.Load<BlockType>("res://blocks/data/gravel.tres");

    [Export]
    public int HouseCount { get; set; } = 4;
    [Export]
    public double HouseDistance { get; set; } = 14.0;
    [Export]
    public int WallHeight { get; set; } = 4;

    public override void Draw(LandmarkPlan plan, RandomNumberGenerator rng, TerrainShape shape)
    {
        double firstAngle = rng.Randf() * Math.Tau;
        for (int houseIndex = 0; houseIndex < HouseCount; houseIndex++)
        {
            double angle = firstAngle + (houseIndex + (double)rng.RandfRange(-0.12f, 0.12f)) * Math.Tau / HouseCount;
            Vector2I house = (Vector2I)(Vector2.FromAngle((float)angle) * (float)HouseDistance).RoundHalfAwayFromZero();
            DrawPath(plan, house, rng, shape);
            RuinedHouse.DrawHouse(plan, OnGround(plan, house, shape), WallHeight, rng, shape);
        }
        DrawWell(plan, rng, shape);
    }

    private void DrawPath(LandmarkPlan plan, Vector2I to, RandomNumberGenerator rng, TerrainShape shape)
    {
        for (int step = 0; step < Rounding.RoundToInt(HouseDistance); step++)
        {
            Vector2I middle = (Vector2I)((Vector2)to * step / (float)HouseDistance).RoundHalfAwayFromZero();
            foreach (Vector2I side in new Vector2I[] { Vector2I.Zero, Vector2I.Right, Vector2I.Down })
            {
                if (rng.Randf() < 0.75)
                {
                    plan.Put(OnGround(plan, middle + side, shape) + Vector3I.Down, Path.GetId());
                }
            }
        }
    }

    private void DrawWell(LandmarkPlan plan, RandomNumberGenerator rng, TerrainShape shape)
    {
        for (int z = -1; z < 2; z++)
        {
            for (int x = -1; x < 2; x++)
            {
                if (x == 0 && z == 0)
                {
                    plan.PutBox(new Vector3I(0, -4, 0), new Vector3I(0, -1, 0), BlockRegistry.WaterId);
                    continue;
                }
                plan.PutBox(new Vector3I(x, -5, z), new Vector3I(x, 0, z), RuinedHouse.PickBrick(rng));
                plan.PutSupport(new Vector3I(x, 0, z), RuinedHouse.PickBrick(rng), shape);
            }
        }
        foreach (int x in new int[] { -1, 1 })
        {
            plan.PutBox(new Vector3I(x, 1, 0), new Vector3I(x, 2, 0), BlockRegistry.LogId);
        }
        plan.PutBox(new Vector3I(-1, 3, 0), new Vector3I(1, 3, 0), RuinedHouse.Planks.GetId());
    }

    private static Vector3I OnGround(LandmarkPlan plan, Vector2I column, TerrainShape shape)
    {
        int ground = shape.GetSurfaceHeight(plan.Origin.X + column.X, plan.Origin.Z + column.Y);
        return new Vector3I(column.X, ground - plan.Origin.Y, column.Y);
    }
}
