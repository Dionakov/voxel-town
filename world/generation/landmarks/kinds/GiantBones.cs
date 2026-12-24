using System;
using Godot;

namespace VoxelTown;

/// <summary>The skeleton of a huge animal, half buried: a skull, a spine and arching ribs.</summary>
[Tool]
[GlobalClass]
public partial class GiantBones : Landmark
{
    private static readonly BlockType Bone = GD.Load<BlockType>("res://blocks/data/limestone_block.tres");
    private const int HalfLength = 9;
    private const int RibSpacing = 3;
    private const double RibRadius = 5.0;
    private const double LostRibChance = 0.2;

    public override void Draw(LandmarkPlan plan, SeededRandom rng, TerrainShape shape)
    {
        bool isAlongX = rng.NextFraction() < 0.5f;
        for (int along = -HalfLength; along < HalfLength + 1; along++)
        {
            // Ribs and spine get smaller towards the tail.
            double size = Mathf.Lerp(0.45, 1.0, (along + HalfLength) / (HalfLength * 2.0));
            int spineY = Rounding.RoundToInt(RibRadius * size);
            PutBone(plan, new Vector3I(along, spineY, 0), isAlongX);
            if (Mathf.PosMod(along, RibSpacing) != 0)
                continue;
            PutBone(plan, new Vector3I(along, spineY + 1, 0), isAlongX);
            foreach (int side in new[] { -1, 1 })
            {
                if (rng.NextFraction() > LostRibChance)
                {
                    DrawRib(plan, along, side, RibRadius * size, isAlongX);
                }
            }
        }
        DrawSkull(plan, HalfLength + 1, isAlongX);
    }

    /// <summary>A quarter circle from the spine down into the ground.</summary>
    private static void DrawRib(LandmarkPlan plan, int along, int side, double radius, bool isAlongX)
    {
        int stepCount = Mathf.CeilToInt(radius * 2.5);
        for (int step = 0; step < stepCount + 1; step++)
        {
            double angle = step / (double)stepCount * Math.PI * 0.62;
            PutBone(plan, new Vector3I(along, Rounding.RoundToInt(Mathf.Cos(angle) * radius), side * Rounding.RoundToInt(Mathf.Sin(angle) * radius)), isAlongX);
        }
    }

    private static void DrawSkull(LandmarkPlan plan, int first, bool isAlongX)
    {
        for (int along = first; along < first + 4; along++)
        {
            int halfWidth = along < first + 3 ? 2 : 1;
            for (int y = 0; y < 5; y++)
            {
                for (int side = -halfWidth; side < halfWidth + 1; side++)
                {
                    bool isEye = y == 3 && Mathf.Abs(side) == halfWidth && along == first + 1;
                    bool isMouth = y == 1 && along > first + 1;
                    if (!isEye && !isMouth)
                    {
                        PutBone(plan, new Vector3I(along, y, side), isAlongX);
                    }
                }
            }
        }
    }

    private static void PutBone(LandmarkPlan plan, Vector3I offset, bool isAlongX)
    {
        plan.Put(isAlongX ? offset : new Vector3I(offset.Z, offset.Y, offset.X), Bone.Id);
    }
}
