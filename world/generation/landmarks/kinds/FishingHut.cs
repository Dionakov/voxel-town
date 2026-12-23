using System;
using Godot;

namespace VoxelTown;

/// <summary>A small wooden hut on a frozen lake, with a hole in the ice beside it.</summary>
[Tool]
[GlobalClass]
public partial class FishingHut : Landmark
{
    public static readonly BlockType Planks = GD.Load<BlockType>("res://blocks/data/planks.tres");
    public static readonly BlockType Roof = GD.Load<BlockType>("res://blocks/data/snow.tres");
    public const int HalfWidth = 2;
    public const int WallHeight = 3;
    public const int HoleDistance = 4;
    public const int WaterAround = 6;

    public override bool StandsInWater() => true;

    public override bool Fits(Vector2I column, TerrainShape shape)
    {
        for (int step = 0; step < 8; step++)
        {
            Vector2I edge = column + (Vector2I)(Vector2.FromAngle((float)(step * Math.Tau / 8.0)) * WaterAround).RoundHalfAwayFromZero();
            if (!shape.GetBiome(edge.X, edge.Y).IsFrozen || shape.GetSurfaceHeight(edge.X, edge.Y) >= Terrain.WaterLevel)
                return false;
        }
        return true;
    }

    public override void Draw(LandmarkPlan plan, RandomNumberGenerator _rng, TerrainShape _shape)
    {
        int onIce = Terrain.WaterLevel - plan.Origin.Y;
        for (int x = -HalfWidth; x < HalfWidth + 1; x++)
        {
            for (int z = -HalfWidth; z < HalfWidth + 1; z++)
            {
                bool isCorner = Mathf.Abs(x) == HalfWidth && Mathf.Abs(z) == HalfWidth;
                bool isWall = Mathf.Abs(x) == HalfWidth || Mathf.Abs(z) == HalfWidth;
                plan.Put(new Vector3I(x, onIce - 1, z), Planks.GetId());
                for (int y = 0; y < WallHeight; y++)
                {
                    bool isDoor = z == HalfWidth && x == 0 && y < 2;
                    bool isWindow = z == 0 && y == 1;
                    if (isCorner)
                    {
                        plan.Put(new Vector3I(x, onIce + y, z), BlockRegistry.LogId);
                    }
                    else if (isWall && !isDoor && !isWindow)
                    {
                        plan.Put(new Vector3I(x, onIce + y, z), Planks.GetId());
                    }
                }
            }
        }
        for (int layer = 0; layer < HalfWidth + 1; layer++)
        {
            int half = HalfWidth + 1 - layer;
            plan.PutBox(new Vector3I(-half, onIce + WallHeight + layer, -HalfWidth), new Vector3I(half, onIce + WallHeight + layer, HalfWidth), Roof.GetId());
        }
        plan.Put(new Vector3I(0, onIce - 1, HoleDistance), BlockRegistry.WaterId);
        plan.PutBox(new Vector3I(1, onIce, HoleDistance), new Vector3I(1, onIce + 1, HoleDistance), BlockRegistry.LogId);
    }
}
