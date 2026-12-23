using System.Collections.Generic;
using System;
using Godot;

namespace VoxelTown;

/// <summary>Warm pools in the cold: magma glows under the water, and the ground around them is green.</summary>
[Tool]
[GlobalClass]
public partial class HotSpring : Landmark
{
    public static readonly BlockType Rim = GD.Load<BlockType>("res://blocks/data/limestone_block.tres");
    public static readonly BlockType WarmGround = GD.Load<BlockType>("res://blocks/data/moss.tres");
    public static readonly BlockType Heat = GD.Load<BlockType>("res://blocks/data/magma.tres");
    public const int PoolDepth = 2;

    [Export]
    public int PoolCount { get; set; } = 3;

    public override void Draw(LandmarkPlan plan, RandomNumberGenerator rng, TerrainShape shape)
    {
        List<Vector3> pools = [new Vector3(0, 0, 4.2f)];
        double firstAngle = rng.Randf() * Math.Tau;
        for (int index = 1; index < PoolCount; index++)
        {
            Vector2 middle = Vector2.FromAngle((float)(firstAngle + (index - 1) * (double)rng.RandfRange(1.8f, 3.0f))) * 7.0f;
            pools.Add(new Vector3(middle.X, middle.Y, rng.RandfRange(2.2f, 3.0f)));
        }
        for (int z = -Reach; z < Reach + 1; z++)
        {
            for (int x = -Reach; x < Reach + 1; x++)
            {
                double fromShore = double.PositiveInfinity;
                Vector3 pool = default;
                foreach (Vector3 candidate in pools)
                {
                    double distance = (double)new Vector2(x, z).DistanceTo(new Vector2(candidate.X, candidate.Y)) - candidate.Z;
                    if (distance < fromShore)
                    {
                        fromShore = distance;
                        pool = candidate;
                    }
                }
                DrawColumn(plan, new Vector2I(x, z), fromShore + rng.Randf() * 0.5, GetWaterLevel(plan, pool, shape), shape);
            }
        }
    }

    /// <summary>Each pool is as low as the lowest ground around it, so its rim holds the water.</summary>
    private int GetWaterLevel(LandmarkPlan plan, Vector3 pool, TerrainShape shape)
    {
        int lowest = shape.GetSurfaceHeight(plan.Origin.X + Rounding.RoundToInt(pool.X), plan.Origin.Z + Rounding.RoundToInt(pool.Y));
        for (int step = 0; step < 8; step++)
        {
            Vector2 edge = new Vector2(pool.X, pool.Y) + Vector2.FromAngle((float)(step * Math.Tau / 8.0)) * pool.Z;
            lowest = Mathf.Min(lowest, shape.GetSurfaceHeight(plan.Origin.X + Rounding.RoundToInt(edge.X), plan.Origin.Z + Rounding.RoundToInt(edge.Y)));
        }
        return lowest - plan.Origin.Y;
    }

    private void DrawColumn(LandmarkPlan plan, Vector2I column, double fromShore, int waterLevel, TerrainShape shape)
    {
        int ground = shape.GetSurfaceHeight(plan.Origin.X + column.X, plan.Origin.Z + column.Y) - plan.Origin.Y;
        if (fromShore < 0.0)
        {
            plan.PutBox(new Vector3I(column.X, waterLevel, column.Y), new Vector3I(column.X, Mathf.Max(ground, waterLevel), column.Y), BlockRegistry.AirId);
            plan.PutBox(new Vector3I(column.X, waterLevel - PoolDepth, column.Y), new Vector3I(column.X, waterLevel - 1, column.Y), BlockRegistry.WaterId);
            BlockType bed = fromShore < -1.5 ? Heat : Rim;
            plan.Put(new Vector3I(column.X, waterLevel - PoolDepth - 1, column.Y), bed.GetId());
        }
        else if (fromShore < 1.6)
        {
            plan.PutBox(new Vector3I(column.X, waterLevel - PoolDepth - 1, column.Y), new Vector3I(column.X, Mathf.Max(ground, waterLevel) - 1, column.Y), Rim.GetId());
        }
        else if (fromShore < 4.0 && ((Vector2)column).Length() <= Reach)
        {
            plan.Put(new Vector3I(column.X, ground - 1, column.Y), WarmGround.GetId());
        }
    }
}
