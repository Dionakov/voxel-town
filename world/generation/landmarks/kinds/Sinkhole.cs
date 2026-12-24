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
    /// <summary>The plant that hangs from the edge.</summary>
    [Export]
    public BlockType Vines { get; set; } = null!;
    [Export]
    public BlockType Wall { get; set; } = null!;

    public override void Draw(LandmarkPlan plan, SeededRandom rng, TerrainShape shape)
    {
        int depth = rng.NextInt(MinDepth, MaxDepth);
        double firstAngle = rng.NextFraction() * Math.Tau;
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
                    plan.PutBox(new Vector3I(x, -depth - PoolDepth, z), new Vector3I(x, ground - 4, z), Wall.Id);
                    continue;
                }
                plan.PutBox(new Vector3I(x, -depth, z), new Vector3I(x, ground - 1, z), BlockId.Air);
                plan.PutBox(new Vector3I(x, -depth - PoolDepth, z), new Vector3I(x, -depth - 1, z), BlockId.Water);
                plan.Put(new Vector3I(x, -depth - PoolDepth - 1, z), Wall.Id);
                if (fromCenter > Radius - LedgeWidth)
                {
                    DrawLedge(plan, new Vector2I(x, z), firstAngle, depth, ground);
                }
                if (fromCenter > Radius - 1.0 && rng.NextFraction() < 0.3)
                {
                    int vineLength = rng.NextInt(2, 7);
                    for (int y = 0; y < vineLength; y++)
                    {
                        Vector3I hanging = new Vector3I(x, ground - 1 - y, z);
                        if (plan.Blocks[plan.Origin + hanging] == BlockId.Air)
                        {
                            plan.Put(hanging, Vines.Id);
                        }
                    }
                }
            }
        }
    }

    /// <summary>Draws a spiral staircase along the wall. It goes down one block every 1.5 blocks of walking.</summary>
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
                plan.Put(new Vector3I(column.X, y, column.Y), Wall.Id);
            }
            step += blocksPerTurn;
        }
    }
}
