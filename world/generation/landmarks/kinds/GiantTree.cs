using System;
using Godot;

namespace VoxelTown;

/// <summary>A tree several times taller than the others, visible from far away.</summary>
[Tool]
[GlobalClass]
public partial class GiantTree : Landmark
{
    [Export]
    public TreeSpecies Species { get; set; } = null!;
    [Export]
    public int MinHeight { get; set; } = 17;
    [Export]
    public int MaxHeight { get; set; } = 22;
    [Export]
    public int CanopyRadius { get; set; } = 7;

    public override void Draw(LandmarkPlan plan, SeededRandom rng, TerrainShape shape)
    {
        int height = rng.NextInt(MinHeight, MaxHeight);
        BlockId logId = Species.LogBlock.Id;
        for (int z = -1; z < 2; z++)
        {
            for (int x = -1; x < 2; x++)
            {
                plan.PutSupport(new Vector3I(x, 0, z), logId, shape);
                plan.PutBox(new Vector3I(x, 0, z), new Vector3I(x, height, z), logId);
            }
        }
        // Roots.
        foreach (Vector3I direction in new Vector3I[] { Vector3I.Left, Vector3I.Right, Vector3I.Forward, Vector3I.Back })
        {
            int rootHeight = rng.NextInt(1, 3);
            for (int y = 0; y < rootHeight; y++)
            {
                plan.Put(direction * 2 + new Vector3I(0, y, 0), logId);
            }
            plan.PutSupport(direction * 2 + Vector3I.Up, logId, shape);
            plan.PutSupport(direction * 3 + Vector3I.Up, logId, shape);
        }
        DrawLeafBall(plan, new Vector3I(0, height, 0), CanopyRadius, rng);
        for (int branchIndex = 0; branchIndex < 5; branchIndex++)
        {
            double angle = (branchIndex + (double)rng.NextFraction()) * Math.Tau / 5.0;
            Vector3 tip = new Vector3((float)(Mathf.Cos(angle) * CanopyRadius), 0.0f, (float)(Mathf.Sin(angle) * CanopyRadius));
            Vector3 from = new Vector3(0, height - rng.NextInt(4, 8), 0);
            Vector3I to = (Vector3I)(from + tip + new Vector3(0, 3, 0)).RoundHalfAwayFromZero();
            for (int step = 0; step < CanopyRadius + 1; step++)
            {
                plan.Put((Vector3I)from.Lerp((Vector3)to, (float)(step / (double)CanopyRadius)).RoundHalfAwayFromZero(), logId);
            }
            DrawLeafBall(plan, to, CanopyRadius / 2, rng);
        }
    }

    private void DrawLeafBall(LandmarkPlan plan, Vector3I center, int radius, SeededRandom rng)
    {
        for (int y = -radius; y < radius + 1; y++)
        {
            for (int z = -radius; z < radius + 1; z++)
            {
                for (int x = -radius; x < radius + 1; x++)
                {
                    // Flatter than a ball, with a ragged edge.
                    double fromCenter = new Vector3(x, (float)(y * 1.7), z).Length() + rng.NextFraction() * 1.2;
                    Vector3I block = plan.Origin + center + new Vector3I(x, y, z);
                    if (fromCenter <= radius && !plan.Blocks.ContainsKey(block))
                    {
                        plan.Blocks[block] = Species.LeavesBlock.Id;
                    }
                }
            }
        }
    }
}
