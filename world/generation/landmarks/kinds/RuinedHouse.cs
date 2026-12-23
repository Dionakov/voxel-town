using Godot;

namespace VoxelTown;

/// <summary>Four crumbling walls around what's left of a plank floor.</summary>
[Tool]
[GlobalClass]
public partial class RuinedHouse : Landmark
{
    public static readonly BlockType StoneBricks = GD.Load<BlockType>("res://blocks/data/stone_bricks.tres");
    public static readonly BlockType MossyBricks = GD.Load<BlockType>("res://blocks/data/mossy_stone_bricks.tres");
    public static readonly BlockType Planks = GD.Load<BlockType>("res://blocks/data/planks.tres");

    [Export]
    public int WallHeight { get; set; } = 5;

    public override void Draw(LandmarkPlan plan, RandomNumberGenerator rng, TerrainShape shape)
    {
        DrawHouse(plan, Vector3I.Zero, WallHeight, rng, shape);
    }

    /// <summary>center: in the middle of the floor, one block above it.</summary>
    public static void DrawHouse(LandmarkPlan plan, Vector3I center, int wallHeight, RandomNumberGenerator rng, TerrainShape shape)
    {
        Vector2I half = new Vector2I(rng.RandiRange(3, 5), rng.RandiRange(3, 4));
        plan.PutBox(center + new Vector3I(-half.X, 0, -half.Y), center + new Vector3I(half.X, wallHeight + 1, half.Y), BlockRegistry.AirId);
        // Walls crumble from one corner to the opposite one.
        Vector2 intactCorner = new Vector2(rng.Randf() < 0.5f ? half.X : -half.X, rng.Randf() < 0.5f ? half.Y : -half.Y);
        int doorX = rng.RandiRange(-half.X + 2, half.X - 2);
        for (int z = -half.Y; z < half.Y + 1; z++)
        {
            for (int x = -half.X; x < half.X + 1; x++)
            {
                bool isCorner = Mathf.Abs(x) == half.X && Mathf.Abs(z) == half.Y;
                bool isWall = Mathf.Abs(x) == half.X || Mathf.Abs(z) == half.Y;
                plan.PutSupport(center + new Vector3I(x, 0, z), PickBrick(rng), shape);
                if (!isWall)
                {
                    if (rng.Randf() < 0.7)
                    {
                        plan.Put(center + new Vector3I(x, -1, z), Planks.GetId());
                    }
                    continue;
                }
                double decay = (double)new Vector2(x, z).DistanceTo(intactCorner) / ((Vector2)half * 2.0f).Length();
                int height = Rounding.RoundToInt(wallHeight * (1.3 - decay * 0.9) + rng.RandfRange(-0.8f, 0.8f));
                if (z == -half.Y && x == doorX)
                {
                    height = 0;
                }
                for (int y = 0; y < Mathf.Clamp(height, 0, wallHeight); y++)
                {
                    bool isWindow = y == 1 && !isCorner && (x + z) % 3 == 0;
                    if (isCorner)
                    {
                        plan.Put(center + new Vector3I(x, y, z), BlockRegistry.LogId);
                    }
                    else if (!isWindow)
                    {
                        plan.Put(center + new Vector3I(x, y, z), PickBrick(rng));
                    }
                }
            }
        }
    }

    public static int PickBrick(RandomNumberGenerator rng) => (rng.Randf() < 0.4 ? MossyBricks : StoneBricks).GetId();
}
