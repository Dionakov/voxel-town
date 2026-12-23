using System;
using Godot;

namespace VoxelTown;

/// <summary>A round ruined tower with a staircase inside: climb it to see where to go next.</summary>
[Tool]
[GlobalClass]
public partial class Watchtower : Landmark
{
    public const double Radius = 4.3;

    [Export]
    public int MinHeight { get; set; } = 13;
    [Export]
    public int MaxHeight { get; set; } = 19;

    public override void Draw(LandmarkPlan plan, RandomNumberGenerator rng, TerrainShape shape)
    {
        int height = rng.RandiRange(MinHeight, MaxHeight);
        int half = Mathf.CeilToInt(Radius);
        for (int z = -half; z < half + 1; z++)
        {
            for (int x = -half; x < half + 1; x++)
            {
                double fromCenter = new Vector2(x, z).Length();
                if (fromCenter > Radius)
                    continue;
                bool isWall = fromCenter > Radius - 1.1;
                plan.PutSupport(new Vector3I(x, 0, z), RuinedHouse.PickBrick(rng), shape);
                plan.Put(new Vector3I(x, -1, z), RuinedHouse.PickBrick(rng));
                for (int y = 0; y < height + 1; y++)
                {
                    bool isWindow = y % 5 == 3 && (x == 0 || z == 0);
                    if (isWall && !isWindow)
                    {
                        plan.Put(new Vector3I(x, y, z), RuinedHouse.PickBrick(rng));
                    }
                    else if (!isWall)
                    {
                        bool isStair = IsStair(x, z, y);
                        plan.Put(new Vector3I(x, y, z), isStair ? RuinedHouse.Planks.GetId() : BlockRegistry.AirId);
                    }
                }
                // The parapet has lost most of its blocks.
                if (isWall && rng.Randf() < 0.45)
                {
                    plan.Put(new Vector3I(x, height + 1, z), RuinedHouse.PickBrick(rng));
                }
            }
        }
        plan.PutBox(new Vector3I(0, 0, half - 1), new Vector3I(0, 1, half), BlockRegistry.AirId);
    }

    /// <summary>The ring of blocks inside the wall goes up one block every twelfth of a turn.</summary>
    private static bool IsStair(int x, int z, int y)
    {
        if (x == 0 && z == 0)
            return false;
        int step = Mathf.PosMod(Mathf.FloorToInt(new Vector2(x, z).Angle() / Math.Tau * 12.0), 12);
        return new Vector2(x, z).Length() > 1.2 && Mathf.PosMod(y, 12) == step;
    }
}
