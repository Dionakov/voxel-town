using Godot;

namespace VoxelTown;

/// <summary>A paved path under a row of red gates, up to a glowing stone.</summary>
[Tool]
[GlobalClass]
public partial class GatePath : Landmark
{
    public static readonly BlockType Gate = GD.Load<BlockType>("res://blocks/data/red_rock.tres");
    public static readonly BlockType ShrineLight = GD.Load<BlockType>("res://blocks/data/glow_crystal.tres");
    public const int GateHalfWidth = 3;
    public const int GateHeight = 5;
    public const int BlocksBetweenGates = 6;

    public override void Draw(LandmarkPlan plan, RandomNumberGenerator rng, TerrainShape shape)
    {
        bool isAlongX = rng.Randf() < 0.5f;
        int last = Reach - 3;
        for (int along = -last; along < last + 1; along++)
        {
            for (int across = -1; across < 2; across++)
            {
                Vector3I stone = OnGround(plan, shape, isAlongX, along, across);
                plan.Put(stone + Vector3I.Down, RuinedHouse.PickBrick(rng));
                plan.Put(stone, BlockRegistry.AirId);
            }
            if (along < last - 2 && Mathf.PosMod(along + last, BlocksBetweenGates) == 0)
            {
                DrawGate(plan, shape, isAlongX, along);
            }
        }
        DrawShrine(plan, OnGround(plan, shape, isAlongX, last, 0), rng);
    }

    private void DrawGate(LandmarkPlan plan, TerrainShape shape, bool isAlongX, int along)
    {
        int top = OnGround(plan, shape, isAlongX, along, 0).Y + GateHeight;
        for (int across = -GateHalfWidth - 1; across < GateHalfWidth + 2; across++)
        {
            Vector3I foot = OnGround(plan, shape, isAlongX, along, across);
            plan.Put(new Vector3I(foot.X, top, foot.Z), Gate.GetId());
            if (Mathf.Abs(across) <= GateHalfWidth)
            {
                plan.Put(new Vector3I(foot.X, top - 2, foot.Z), Gate.GetId());
            }
            if (Mathf.Abs(across) == GateHalfWidth)
            {
                plan.PutBox(foot, new Vector3I(foot.X, top, foot.Z), Gate.GetId());
            }
        }
    }

    private void DrawShrine(LandmarkPlan plan, Vector3I center, RandomNumberGenerator rng)
    {
        for (int x = -2; x < 3; x++)
        {
            for (int z = -2; z < 3; z++)
            {
                plan.PutBox(center + new Vector3I(x, -2, z), center + new Vector3I(x, -1, z), RuinedHouse.PickBrick(rng));
            }
        }
        plan.PutBox(center, center + Vector3I.Up, BlockRegistry.StoneId);
        plan.Put(center + Vector3I.Up * 2, ShrineLight.GetId());
    }

    private Vector3I OnGround(LandmarkPlan plan, TerrainShape shape, bool isAlongX, int along, int across)
    {
        Vector2I column = isAlongX ? new Vector2I(along, across) : new Vector2I(across, along);
        return new Vector3I(column.X, shape.GetSurfaceHeight(plan.Origin.X + column.X, plan.Origin.Z + column.Y) - plan.Origin.Y, column.Y);
    }
}
