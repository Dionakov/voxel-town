using Godot;

namespace VoxelTown;

/// <summary>A roofless workshop whose furnace still burns, under a tall chimney.</summary>
[Tool]
[GlobalClass]
public partial class OldForge : Landmark
{
    private static readonly BlockType Bricks = GD.Load<BlockType>("res://blocks/data/stone_bricks.tres");
    private static readonly BlockType Fire = GD.Load<BlockType>("res://blocks/data/magma.tres");
    private const int HalfWidth = 4;
    private const int WallHeight = 3;
    private const int ChimneyHeight = 11;

    public override void Draw(LandmarkPlan plan, SeededRandom rng, TerrainShape shape)
    {
        plan.PutBox(new Vector3I(-HalfWidth, 0, -HalfWidth), new Vector3I(HalfWidth, ChimneyHeight, HalfWidth), BlockId.Air);
        for (int x = -HalfWidth; x < HalfWidth + 1; x++)
        {
            for (int z = -HalfWidth; z < HalfWidth + 1; z++)
            {
                plan.PutSupport(new Vector3I(x, 0, z), Bricks.Id, shape);
                plan.Put(new Vector3I(x, -1, z), Bricks.Id);
                bool isWall = Mathf.Abs(x) == HalfWidth || Mathf.Abs(z) == HalfWidth;
                bool isDoor = z == HalfWidth && Mathf.Abs(x) <= 1;
                if (isWall && !isDoor)
                {
                    int wallHeight = rng.NextInt(1, WallHeight);
                    for (int y = 0; y < wallHeight; y++)
                    {
                        plan.Put(new Vector3I(x, y, z), RuinedHouse.PickBrick(rng));
                    }
                    plan.Put(new Vector3I(x, 0, z), RuinedHouse.PickBrick(rng));
                }
            }
        }
        DrawFurnace(plan, new Vector3I(0, 0, -HalfWidth + 1));
    }

    private static void DrawFurnace(LandmarkPlan plan, Vector3I middle)
    {
        plan.PutBox(middle + new Vector3I(-1, 0, -1), middle + new Vector3I(1, ChimneyHeight, 1), Bricks.Id);
        plan.PutBox(middle + new Vector3I(0, 1, 0), middle + new Vector3I(0, ChimneyHeight, 0), BlockId.Air);
        plan.Put(middle, Fire.Id);
        plan.PutBox(middle + new Vector3I(0, 0, 1), middle + new Vector3I(0, 1, 1), BlockId.Air);
    }
}
