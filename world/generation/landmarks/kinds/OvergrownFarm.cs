using Godot;

namespace VoxelTown;

/// <summary>Rows of wheat gone wild on both sides of a water channel, inside a broken fence.</summary>
[Tool]
[GlobalClass]
public partial class OvergrownFarm : Landmark
{
    public static readonly BlockType Wheat = GD.Load<BlockType>("res://blocks/data/wild_wheat.tres");
    public static readonly BlockType Planks = GD.Load<BlockType>("res://blocks/data/planks.tres");

    [Export]
    public int HalfLength { get; set; } = 7;
    [Export]
    public int HalfWidth { get; set; } = 5;

    public override void Draw(LandmarkPlan plan, RandomNumberGenerator rng, TerrainShape shape)
    {
        plan.PutBox(new Vector3I(-HalfLength, 0, -HalfWidth), new Vector3I(HalfLength, 4, HalfWidth), BlockRegistry.AirId);
        for (int z = -HalfWidth; z < HalfWidth + 1; z++)
        {
            for (int x = -HalfLength; x < HalfLength + 1; x++)
            {
                plan.PutSupport(new Vector3I(x, 0, z), BlockRegistry.DirtId, shape);
                bool isPost = Mathf.Abs(x) == HalfLength && Mathf.Abs(z) == HalfWidth;
                if (Mathf.Abs(x) == HalfLength || Mathf.Abs(z) == HalfWidth)
                {
                    DrawFence(plan, new Vector3I(x, 0, z), isPost || (x + z) % 4 == 0, rng);
                    continue;
                }
                bool isChannel = z == 0;
                plan.Put(new Vector3I(x, -1, z), isChannel ? BlockRegistry.WaterId : BlockRegistry.DirtId);
                plan.Put(new Vector3I(x, -2, z), BlockRegistry.DirtId);
                if (!isChannel && rng.Randf() < 0.8)
                {
                    plan.Put(new Vector3I(x, 0, z), Wheat.GetId());
                }
            }
        }
    }

    private static void DrawFence(LandmarkPlan plan, Vector3I foot, bool isPost, RandomNumberGenerator rng)
    {
        plan.Put(foot + Vector3I.Down, BlockRegistry.GrassId);
        if (isPost)
        {
            plan.Put(foot, BlockRegistry.LogId);
        }
        else if (rng.Randf() < 0.7)
        {
            plan.Put(foot, Planks.GetId());
        }
    }
}
