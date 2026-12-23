using Godot;

namespace VoxelTown;

/// <summary>A stepped pyramid with a doorway on each side, leading to a room lit by a glowing crystal.</summary>
[Tool]
[GlobalClass]
public partial class StepPyramid : Landmark
{
    public static readonly BlockType Crystal = GD.Load<BlockType>("res://blocks/data/glow_crystal.tres");
    public const int RoomHalf = 2;
    public const int RoomHeight = 4;

    [Export]
    public BlockType Walls { get; set; }
    [Export]
    public BlockType WornWalls { get; set; }
    /// <summary>How many of the wall blocks are worn, and how many of the outer ones are missing.</summary>
    [Export(PropertyHint.Range, "0.0,1.0")]
    public double Wear { get; set; } = 0.35;
    [Export]
    public int StepCount { get; set; } = 6;
    [Export]
    public int StepHeight { get; set; } = 2;

    public override void Draw(LandmarkPlan plan, RandomNumberGenerator rng, TerrainShape shape)
    {
        for (int step = 0; step < StepCount; step++)
        {
            int half = (StepCount - step) * 2;
            for (int z = -half; z < half + 1; z++)
            {
                for (int x = -half; x < half + 1; x++)
                {
                    if (step == 0)
                    {
                        plan.PutSupport(new Vector3I(x, 0, z), PickWall(rng), shape);
                    }
                    bool isOuter = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) == half;
                    for (int y = step * StepHeight; y < (step + 1) * StepHeight; y++)
                    {
                        bool hasCrumbled = isOuter && y == (step + 1) * StepHeight - 1 && rng.Randf() < Wear * 0.4;
                        plan.Put(new Vector3I(x, y, z), hasCrumbled ? BlockRegistry.AirId : PickWall(rng));
                    }
                }
            }
        }
        plan.PutBox(new Vector3I(-RoomHalf, 0, -RoomHalf), new Vector3I(RoomHalf, RoomHeight - 1, RoomHalf), BlockRegistry.AirId);
        int halfBase = StepCount * 2;
        plan.PutBox(new Vector3I(-halfBase, 0, 0), new Vector3I(halfBase, 2, 0), BlockRegistry.AirId);
        plan.PutBox(new Vector3I(0, 0, -halfBase), new Vector3I(0, 2, halfBase), BlockRegistry.AirId);
        plan.Put(Vector3I.Zero, Walls.GetId());
        plan.Put(Vector3I.Up, Crystal.GetId());
        foreach (Vector2I corner in new Vector2I[] { new Vector2I(-1, -1), new Vector2I(1, -1), new Vector2I(-1, 1), new Vector2I(1, 1) })
        {
            plan.Put(new Vector3I(corner.X * RoomHalf, RoomHeight - 1, corner.Y * RoomHalf), Crystal.GetId());
        }
    }

    private int PickWall(RandomNumberGenerator rng) => (rng.Randf() < Wear ? WornWalls : Walls).GetId();
}
