using Godot;

namespace VoxelTown;

/// <summary>Rows of pillars on a stone floor, some broken, some still above the water.</summary>
[Tool]
[GlobalClass]
public partial class SunkenTemple : LakeLandmark
{
    public const int HalfLength = 9;
    public const int HalfWidth = 5;
    public const int BlocksBetweenPillars = 3;
    public const int RoofAboveWater = 3;
    public static readonly BlockType Light = GD.Load<BlockType>("res://blocks/data/glow_crystal.tres");

    public override void Draw(LandmarkPlan plan, RandomNumberGenerator rng, TerrainShape shape)
    {
        bool isAlongX = rng.Randf() < 0.5f;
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
        plan.PutBox(new Vector3I(0, 1, 0), new Vector3I(0, 2, 0), BlockRegistry.StoneId);
        plan.Put(new Vector3I(0, 3, 0), Light.GetId());
    }

    private void DrawPillar(LandmarkPlan plan, Vector3I foot, int roof, RandomNumberGenerator rng)
    {
        bool isWhole = rng.Randf() < 0.5f;
        int top = isWhole ? roof : rng.RandiRange(2, roof - 1);
        plan.PutBox(foot, new Vector3I(foot.X, top, foot.Z), RuinedHouse.PickBrick(rng));
        if (isWhole)
        {
            plan.PutBox(new Vector3I(foot.X - 1, top + 1, foot.Z - 1), new Vector3I(foot.X + 1, top + 1, foot.Z + 1), RuinedHouse.PickBrick(rng));
        }
    }
}
