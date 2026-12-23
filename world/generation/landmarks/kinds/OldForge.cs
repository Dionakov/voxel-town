using Godot;

namespace VoxelTown;

/// <summary>A roofless workshop whose furnace still burns, under a tall chimney.</summary>
[Tool]
[GlobalClass]
public partial class OldForge : Landmark
{
    public static readonly BlockType Bricks = GD.Load<BlockType>("res://blocks/data/stone_bricks.tres");
    public static readonly BlockType Fire = GD.Load<BlockType>("res://blocks/data/magma.tres");
    public const int HalfWidth = 4;
    public const int WallHeight = 3;
    public const int ChimneyHeight = 11;

    public override void Draw(LandmarkPlan plan, RandomNumberGenerator rng, TerrainShape shape)
    {
        plan.PutBox(new Vector3I(-HalfWidth, 0, -HalfWidth), new Vector3I(HalfWidth, ChimneyHeight, HalfWidth), BlockRegistry.AirId);
        for (int x = -HalfWidth; x < HalfWidth + 1; x++)
        {
            for (int z = -HalfWidth; z < HalfWidth + 1; z++)
            {
                plan.PutSupport(new Vector3I(x, 0, z), Bricks.GetId(), shape);
                plan.Put(new Vector3I(x, -1, z), Bricks.GetId());
                bool isWall = Mathf.Abs(x) == HalfWidth || Mathf.Abs(z) == HalfWidth;
                bool isDoor = z == HalfWidth && Mathf.Abs(x) <= 1;
                if (isWall && !isDoor)
                {
                    int wallHeight = rng.RandiRange(1, WallHeight);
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

    private void DrawFurnace(LandmarkPlan plan, Vector3I middle)
    {
        plan.PutBox(middle + new Vector3I(-1, 0, -1), middle + new Vector3I(1, ChimneyHeight, 1), Bricks.GetId());
        plan.PutBox(middle + new Vector3I(0, 1, 0), middle + new Vector3I(0, ChimneyHeight, 0), BlockRegistry.AirId);
        plan.Put(middle, Fire.GetId());
        plan.PutBox(middle + new Vector3I(0, 0, 1), middle + new Vector3I(0, 1, 1), BlockRegistry.AirId);
    }
}
