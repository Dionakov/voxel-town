using Godot;

namespace VoxelTown;

/// <summary>Rows of pillars on a stone floor, some broken, some still above the water.</summary>
[Tool]
[GlobalClass]
public partial class SunkenTemple : LakeLandmark
{
    private const int HalfLength = 9;
    private const int HalfWidth = 5;
    private const int BlocksBetweenPillars = 3;
    private const int RoofAboveWater = 3;
    private static readonly BlockType Light = GD.Load<BlockType>("res://blocks/data/glow_crystal.tres");

    public override void Draw(LandmarkPlan plan, SeededRandom rng, TerrainShape shape)
    {
        bool isAlongX = rng.NextFraction() < 0.5f;
        int roof = Terrain.WaterLevel + RoofAboveWater - plan.Origin.Y;
        for (int along = -HalfLength; along < HalfLength + 1; along++)
        {
            for (int side = -HalfWidth; side < HalfWidth + 1; side++)
            {
                Vector3I spot = Shipwreck.Turn(new Vector3I(along, 0, side), isAlongX);
                plan.PutSupport(spot + Vector3I.Up, RuinedHouse.PickBrick(rng), shape);
                bool isPillar = Mathf.Abs(side) == HalfWidth - 1 && Mathf.PosMod(along + HalfLength - 1, BlocksBetweenPillars + 1) == 0;
                if (isPillar)
                {
                    DrawPillar(plan, spot + Vector3I.Up, roof, rng);
                }
            }
        }
        plan.PutBox(new Vector3I(0, 1, 0), new Vector3I(0, 2, 0), BlockId.Stone);
        plan.Put(new Vector3I(0, 3, 0), Light.Id);
    }

    private static void DrawPillar(LandmarkPlan plan, Vector3I foot, int roof, SeededRandom rng)
    {
        bool isWhole = rng.NextFraction() < 0.5f;
        int top = isWhole ? roof : rng.NextInt(2, roof - 1);
        plan.PutBox(foot, new Vector3I(foot.X, top, foot.Z), RuinedHouse.PickBrick(rng));
        if (isWhole)
        {
            plan.PutBox(new Vector3I(foot.X - 1, top + 1, foot.Z - 1), new Vector3I(foot.X + 1, top + 1, foot.Z + 1), RuinedHouse.PickBrick(rng));
        }
    }
}
