using Godot;

namespace VoxelTown;

/// <summary>Wooden huts above the mud, joined by a boardwalk.</summary>
[Tool]
[GlobalClass]
public partial class StiltHuts : Landmark
{
    public static readonly BlockType Planks = GD.Load<BlockType>("res://blocks/data/planks.tres");
    public static readonly BlockType Roof = GD.Load<BlockType>("res://blocks/data/dry_grass.tres");
    public const int FloorY = 3;
    public const int HutHalfWidth = 2;
    public const int WallHeight = 3;
    public const double LostPlankChance = 0.08;

    public override void Draw(LandmarkPlan plan, RandomNumberGenerator rng, TerrainShape shape)
    {
        int last = Reach - HutHalfWidth - 2;
        for (int x = -last; x < last + 1; x++)
        {
            for (int z = -1; z < 2; z++)
            {
                if (rng.Randf() > LostPlankChance)
                {
                    plan.Put(new Vector3I(x, FloorY, z), Planks.GetId());
                }
                if (Mathf.Abs(z) == 1 && Mathf.PosMod(x, 4) == 0)
                {
                    plan.PutSupport(new Vector3I(x, FloorY, z), BlockRegistry.LogId, shape);
                }
            }
        }
        DrawSteps(plan, shape);
        DrawHut(plan, new Vector2I(-last + 2, -HutHalfWidth - 2), 1, rng, shape);
        DrawHut(plan, new Vector2I(last - 2, HutHalfWidth + 2), -1, rng, shape);
    }

    /// <summary>From the middle of the boardwalk down to the ground.</summary>
    private void DrawSteps(LandmarkPlan plan, TerrainShape shape)
    {
        for (int step = 1; step < FloorY + 4; step++)
        {
            for (int x = -1; x < 1; x++)
            {
                plan.PutSupport(new Vector3I(x, FloorY - step + 1, 1 + step), Planks.GetId(), shape);
            }
        }
    }

    private void DrawHut(LandmarkPlan plan, Vector2I center, int doorSide, RandomNumberGenerator rng, TerrainShape shape)
    {
        for (int x = -HutHalfWidth; x < HutHalfWidth + 1; x++)
        {
            for (int z = -HutHalfWidth; z < HutHalfWidth + 1; z++)
            {
                Vector3I floorSpot = new Vector3I(center.X + x, FloorY, center.Y + z);
                plan.Put(floorSpot, Planks.GetId());
                bool isCorner = Mathf.Abs(x) == HutHalfWidth && Mathf.Abs(z) == HutHalfWidth;
                bool isWall = Mathf.Abs(x) == HutHalfWidth || Mathf.Abs(z) == HutHalfWidth;
                bool isDoor = x == 0 && z == HutHalfWidth * doorSide;
                if (isCorner)
                {
                    plan.PutSupport(floorSpot, BlockRegistry.LogId, shape);
                }
                for (int y = 1; y < WallHeight + 1; y++)
                {
                    bool isWindow = y == 2 && x * z == 0;
                    if (isCorner)
                    {
                        plan.Put(floorSpot + Vector3I.Up * y, BlockRegistry.LogId);
                    }
                    else if (isWall && !isWindow && !(isDoor && y < WallHeight) && rng.Randf() > LostPlankChance)
                    {
                        plan.Put(floorSpot + Vector3I.Up * y, Planks.GetId());
                    }
                }
            }
        }
        for (int layer = 0; layer < HutHalfWidth + 2; layer++)
        {
            int half = HutHalfWidth + 1 - layer;
            plan.PutBox(
                new Vector3I(center.X - HutHalfWidth - 1, FloorY + WallHeight + 1 + layer, center.Y - half),
                new Vector3I(center.X + HutHalfWidth + 1, FloorY + WallHeight + 1 + layer, center.Y + half), Roof.GetId());
        }
    }
}
