using System;
using Godot;

namespace VoxelTown;

/// <summary>A ring of standing stones, some fallen, some still joined by a lintel.</summary>
[Tool]
[GlobalClass]
public partial class StoneCircle : Landmark
{
    public static readonly BlockType Stone = GD.Load<BlockType>("res://blocks/data/stone.tres");
    public static readonly BlockType Altar = GD.Load<BlockType>("res://blocks/data/mossy_stone_bricks.tres");

    [Export]
    public double Radius { get; set; } = 7.0;
    [Export]
    public int StoneCount { get; set; } = 9;

    public override void Draw(LandmarkPlan plan, RandomNumberGenerator rng, TerrainShape shape)
    {
        Vector3I previousTop = Vector3I.Zero;
        bool wasStanding = false;
        for (int stoneIndex = 0; stoneIndex < StoneCount + 1; stoneIndex++)
        {
            double angle = stoneIndex * Math.Tau / StoneCount;
            Vector3I foot = new Vector3I(Rounding.RoundToInt(Mathf.Cos(angle) * Radius), 0, Rounding.RoundToInt(Mathf.Sin(angle) * Radius));
            bool isStanding = rng.Randf() < 0.8;
            int height = isStanding ? 4 : rng.RandiRange(1, 2);
            plan.PutSupport(foot, Stone.GetId(), shape);
            for (int y = 0; y < height; y++)
            {
                plan.Put(foot + new Vector3I(0, y, 0), Stone.GetId());
            }
            Vector3I top = foot + new Vector3I(0, 4, 0);
            if (isStanding && wasStanding && rng.Randf() < 0.6)
            {
                DrawLintel(plan, previousTop, top);
            }
            previousTop = top;
            wasStanding = isStanding;
        }
        plan.PutBox(new Vector3I(-1, -1, -1), new Vector3I(1, -1, 1), Altar.GetId());
        plan.Put(Vector3I.Zero, Altar.GetId());
    }

    private static void DrawLintel(LandmarkPlan plan, Vector3I from, Vector3I to)
    {
        int steps = Mathf.Max(Mathf.Abs(to.X - from.X), Mathf.Abs(to.Z - from.Z));
        for (int step = 0; step < steps + 1; step++)
        {
            Vector3 offset = ((Vector3)from).Lerp((Vector3)to, (float)(step / (double)steps));
            plan.Put((Vector3I)offset.RoundHalfAwayFromZero(), Stone.GetId());
        }
    }
}
