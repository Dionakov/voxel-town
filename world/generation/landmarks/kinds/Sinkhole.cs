using System;
using Godot;

namespace VoxelTown;

/// <summary>A deep round hole with a pool at the bottom. A ledge winds down along its wall.</summary>
[Tool]
[GlobalClass]
public partial class Sinkhole : Landmark
{
    public const int PoolDepth = 3;
    public const double LedgeWidth = 2.2;

    [Export]
    public double Radius { get; set; } = 9.0;
    [Export]
    public int MinDepth { get; set; } = 16;
    [Export]
    public int MaxDepth { get; set; } = 26;
    /// <summary>Hangs from the edge.</summary>
    [Export]
    public BlockType Vines { get; set; }
    [Export]
    public BlockType Wall { get; set; }

    public override void Draw(LandmarkPlan plan, RandomNumberGenerator rng, TerrainShape shape)
    {
        int depth = rng.RandiRange(MinDepth, MaxDepth);
        double firstAngle = rng.Randf() * Math.Tau;
        for (int z = -Reach; z < Reach + 1; z++)
        {
            for (int x = -Reach; x < Reach + 1; x++)
            {
                double fromCenter = new Vector2(x, z).Length();
                if (fromCenter > Radius + 1.0)
                    continue;
                int ground = shape.GetSurfaceHeight(plan.Origin.X + x, plan.Origin.Z + z) - plan.Origin.Y;
                if (fromCenter > Radius)
                {
                    plan.PutBox(new Vector3I(x, -depth - PoolDepth, z), new Vector3I(x, ground - 4, z), Wall.GetId());
                    continue;
                }
                plan.PutBox(new Vector3I(x, -depth, z), new Vector3I(x, ground - 1, z), BlockRegistry.AirId);
                plan.PutBox(new Vector3I(x, -depth - PoolDepth, z), new Vector3I(x, -depth - 1, z), BlockRegistry.WaterId);
                plan.Put(new Vector3I(x, -depth - PoolDepth - 1, z), Wall.GetId());
                if (fromCenter > Radius - LedgeWidth)
                {
                    DrawLedge(plan, new Vector2I(x, z), firstAngle, depth, ground);
                }
                if (fromCenter > Radius - 1.0 && rng.Randf() < 0.3)
                {
                    int vineLength = rng.RandiRange(2, 7);
                    for (int y = 0; y < vineLength; y++)
                    {
                        Vector3I hanging = new Vector3I(x, ground - 1 - y, z);
                        if (plan.Blocks[plan.Origin + hanging] == BlockRegistry.AirId)
                        {
                            plan.Put(hanging, Vines.GetId());
                        }
                    }
                }
            }
        }
    }

    /// <summary>One block down every 1.5 blocks of walking: a spiral staircase.</summary>
    private void DrawLedge(LandmarkPlan plan, Vector2I column, double firstAngle, int depth, int ground)
    {
        double turn = Mathf.PosMod(((Vector2)column).Angle() - firstAngle, Math.Tau) / Math.Tau;
        int blocksPerTurn = Mathf.FloorToInt(Math.Tau * (Radius - 1.0) / 1.5);
        int step = Mathf.FloorToInt(turn * blocksPerTurn);
        while (step <= depth)
        {
            int y = -1 - step;
            if (y < ground)
            {
                plan.Put(new Vector3I(column.X, y, column.Y), Wall.GetId());
            }
            step += blocksPerTurn;
        }
    }
}
