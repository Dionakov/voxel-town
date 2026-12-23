using System;
using Godot;

namespace VoxelTown;

/// <summary>
/// A piece of ground that floats high above the rest, with a tree and glowing crystal on it.
/// Nothing leads up there: the player has to build the way.
/// </summary>
[Tool]
[GlobalClass]
public partial class SkyIsland : Landmark
{
    public static readonly BlockType Crystal = GD.Load<BlockType>("res://blocks/data/glow_crystal.tres");

    [Export]
    public int LowestBase { get; set; } = 26;
    [Export]
    public int HighestBase { get; set; } = 34;
    [Export]
    public double Radius { get; set; } = 9.0;

    public override void Draw(LandmarkPlan plan, RandomNumberGenerator rng, TerrainShape _shape)
    {
        int surface = rng.RandiRange(LowestBase, HighestBase);
        double lobeAngle = rng.Randf() * Math.Tau;
        for (int z = -Reach; z < Reach + 1; z++)
        {
            for (int x = -Reach; x < Reach + 1; x++)
            {
                double edge = Radius + Mathf.Sin(Mathf.Atan2((double)z, x) * 3.0 + lobeAngle) * 1.6;
                double inside = 1.0 - new Vector2(x, z).Length() / edge;
                if (inside <= 0.0)
                    continue;
                int depth = 2 + Rounding.RoundToInt(inside * 9.0 + rng.RandfRange(-0.8f, 0.8f));
                for (int y = 0; y < depth; y++)
                {
                    int blockId = BlockRegistry.StoneId;
                    if (y == 0)
                    {
                        blockId = BlockRegistry.GrassId;
                    }
                    else if (y < 3)
                    {
                        blockId = BlockRegistry.DirtId;
                    }
                    else if (rng.Randf() < 0.12)
                    {
                        blockId = Crystal.GetId();
                    }
                    plan.Put(new Vector3I(x, surface - y, z), blockId);
                }
            }
        }
        DrawTree(plan, new Vector3I(rng.RandiRange(-3, 3), surface + 1, rng.RandiRange(-3, 3)));
    }

    private static void DrawTree(LandmarkPlan plan, Vector3I foot)
    {
        for (int y = 3; y < 6; y++)
        {
            int half = y == 5 ? 1 : 2;
            plan.PutBox(foot + new Vector3I(-half, y, -half), foot + new Vector3I(half, y, half), BlockRegistry.LeavesId);
        }
        plan.PutBox(foot, foot + new Vector3I(0, 4, 0), BlockRegistry.LogId);
    }
}
