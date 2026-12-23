using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>A spring high on a slope whose water falls from ledge to ledge down to a pool.</summary>
[Tool]
[GlobalClass]
public partial class MountainStream : Landmark
{
    public const int LeastDrop = 11;
    public const double PoolRadius = 3.5;

    public override bool Fits(Vector2I column, TerrainShape shape)
    {
        int top = shape.GetSurfaceHeight(column.X, column.Y);
        if (top > HighestGround || !IsSteepAround(column, top, shape))
            return false;
        List<Vector2I> path = FollowSlope(column, shape);
        int bottom = shape.GetSurfaceHeight(path[^1].X, path[^1].Y);
        return top - bottom >= LeastDrop && bottom > Terrain.WaterLevel;
    }

    /// <summary>Rules out most places before the slow walk down the slope.</summary>
    private bool IsSteepAround(Vector2I column, int top, TerrainShape shape)
    {
        foreach (Vector2I direction in new Vector2I[] { Vector2I.Left, Vector2I.Right, Vector2I.Up, Vector2I.Down })
        {
            Vector2I edge = column + direction * (Reach - 8);
            if (top - shape.GetSurfaceHeight(edge.X, edge.Y) >= LeastDrop)
                return true;
        }
        return false;
    }

    public override void Draw(LandmarkPlan plan, RandomNumberGenerator _rng, TerrainShape shape)
    {
        Vector2I spring = new Vector2I(plan.Origin.X, plan.Origin.Z);
        List<Vector2I> path = FollowSlope(spring, shape);
        // The water never goes back up, even where the ground does.
        int waterY = plan.Origin.Y - 1;
        foreach (Vector2I column in path)
        {
            int ground = shape.GetSurfaceHeight(column.X, column.Y);
            int nextWaterY = Mathf.Min(waterY, ground - 1);
            foreach (Vector2I side in new Vector2I[] { Vector2I.Zero, Vector2I.Right, Vector2I.Down, Vector2I.One })
            {
                DrawWater(plan, column + side, nextWaterY, waterY, shape);
            }
            waterY = nextWaterY;
        }
        DrawPool(plan, path[^1], waterY, shape);
    }

    /// <summary>A column of water from the ledge above down to the ledge below, on a stone bed.</summary>
    private void DrawWater(LandmarkPlan plan, Vector2I column, int bottomY, int topY, TerrainShape shape)
    {
        int ground = shape.GetSurfaceHeight(column.X, column.Y);
        plan.Blocks[new Vector3I(column.X, bottomY - 1, column.Y)] = BlockRegistry.StoneId;
        for (int y = bottomY; y < Mathf.Max(ground, topY + 1); y++)
        {
            Vector3I block = new Vector3I(column.X, y, column.Y);
            if (y <= topY)
            {
                plan.Blocks[block] = BlockRegistry.WaterId;
            }
            else if (plan.Blocks.GetValueOrDefault(block) != BlockRegistry.WaterId)
            {
                plan.Blocks[block] = BlockRegistry.AirId;
            }
        }
    }

    private void DrawPool(LandmarkPlan plan, Vector2I center, int waterY, TerrainShape shape)
    {
        for (int z = -4; z < 5; z++)
        {
            for (int x = -4; x < 5; x++)
            {
                double fromCenter = new Vector2(x, z).Length();
                if (fromCenter > PoolRadius + 1.0)
                    continue;
                Vector2I column = center + new Vector2I(x, z);
                int ground = shape.GetSurfaceHeight(column.X, column.Y);
                bool isShore = fromCenter > PoolRadius;
                for (int y = Mathf.Min(ground, waterY - 2); y < waterY + 1; y++)
                {
                    bool isBed = y < waterY - 1;
                    plan.Blocks[new Vector3I(column.X, y, column.Y)] = isShore || isBed ? BlockRegistry.StoneId : BlockRegistry.WaterId;
                }
                for (int y = waterY + 1; y < ground; y++)
                {
                    if (plan.Blocks.GetValueOrDefault(new Vector3I(column.X, y, column.Y)) != BlockRegistry.WaterId)
                    {
                        plan.Blocks[new Vector3I(column.X, y, column.Y)] = BlockRegistry.AirId;
                    }
                }
            }
        }
    }

    /// <summary>Columns from the spring down the steepest way, one step at a time, staying within reach.</summary>
    private List<Vector2I> FollowSlope(Vector2I spring, TerrainShape shape)
    {
        List<Vector2I> path = [spring];
        Vector2I heading = Vector2I.Zero;
        for (int step = 0; step < Reach * 2; step++)
        {
            Vector2I here = path[^1];
            Vector2I best = here;
            double bestHeight = double.PositiveInfinity;
            foreach (Vector2I direction in new Vector2I[] { Vector2I.Left, Vector2I.Right, Vector2I.Up, Vector2I.Down })
            {
                Vector2I next = here + direction;
                if (direction == -heading || path.Contains(next) || (next - spring).Length() > Reach - 6)
                    continue;
                // Looks a few blocks ahead, because the ground comes in flat steps.
                Vector2I ahead = here + direction * 4;
                double height = shape.GetSurfaceHeight(ahead.X, ahead.Y) + shape.GetSurfaceHeight(next.X, next.Y) * 0.5;
                if (height < bestHeight)
                {
                    bestHeight = height;
                    best = next;
                }
            }
            if (best == here)
                break;
            heading = best - here;
            path.Add(best);
        }
        return path;
    }
}
