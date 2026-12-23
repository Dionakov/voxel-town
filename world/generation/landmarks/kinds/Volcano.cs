using System;
using Godot;

namespace VoxelTown;

/// <summary>A cone with a pool of magma in its crater and a few streams down its sides.</summary>
[Tool]
[GlobalClass]
public partial class Volcano : Landmark
{
    public static readonly BlockType Basalt = GD.Load<BlockType>("res://blocks/data/basalt.tres");
    public static readonly BlockType Magma = GD.Load<BlockType>("res://blocks/data/magma.tres");

    [Export]
    public int MinHeight { get; set; } = 22;
    [Export]
    public int MaxHeight { get; set; } = 30;
    [Export]
    public int CraterRadius { get; set; } = 5;
    [Export]
    public int CraterDepth { get; set; } = 5;
    [Export]
    public int StreamCount { get; set; } = 3;

    public override void Draw(LandmarkPlan plan, RandomNumberGenerator rng, TerrainShape shape)
    {
        int rimHeight = rng.RandiRange(MinHeight, MaxHeight);
        double firstStreamAngle = rng.Randf() * Math.Tau;
        for (int z = -Reach; z < Reach + 1; z++)
        {
            for (int x = -Reach; x < Reach + 1; x++)
            {
                double fromCenter = (double)new Vector2(x, z).Length() + rng.RandfRange(-0.4f, 0.4f);
                if (fromCenter > Reach)
                    continue;
                bool isCrater = fromCenter <= CraterRadius;
                double downTheSide = Mathf.Clamp(Mathf.InverseLerp(CraterRadius, Reach, fromCenter), 0.0, 1.0);
                int top = isCrater ? rimHeight - CraterDepth : Rounding.RoundToInt(rimHeight * Mathf.Pow(1.0 - downTheSide, 1.4));
                Vector3I topBlock = new Vector3I(x, top, z);
                plan.PutSupport(topBlock, Basalt.GetId(), shape);
                if (plan.Blocks.ContainsKey(plan.Origin + topBlock + Vector3I.Down) && (isCrater || IsInStream(x, z, firstStreamAngle)))
                {
                    plan.Put(topBlock + Vector3I.Down, Magma.GetId());
                }
            }
        }
    }

    private bool IsInStream(int x, int z, double firstAngle)
    {
        double streamGap = Math.Tau / StreamCount;
        double angle = new Vector2(x, z).Angle() + Mathf.Sin(new Vector2(x, z).Length() * 0.4) * 0.15;
        double angleToStream = Mathf.Abs(Mathf.Wrap(angle - firstAngle, -streamGap / 2.0, streamGap / 2.0));
        return angleToStream * new Vector2(x, z).Length() < 1.0;
    }
}
