using Godot;

namespace VoxelTown;

/// <summary>A round stone tower whose sails no longer turn.</summary>
[Tool]
[GlobalClass]
public partial class Windmill : Landmark
{
    public static readonly BlockType Planks = GD.Load<BlockType>("res://blocks/data/planks.tres");
    public static readonly BlockType Roof = GD.Load<BlockType>("res://blocks/data/red_rock.tres");
    public const double TowerRadius = 3.6;
    public const int Height = 11;
    public const int SailLength = 7;
    public const double LostSailChance = 0.3;

    public override void Draw(LandmarkPlan plan, RandomNumberGenerator rng, TerrainShape shape)
    {
        for (int x = -4; x < 5; x++)
        {
            for (int z = -4; z < 5; z++)
            {
                double fromCenter = new Vector2(x, z).Length();
                // Narrower towards the top.
                for (int y = 0; y < Height; y++)
                {
                    double radius = TowerRadius - y * 0.1;
                    if (fromCenter > radius)
                        continue;
                    bool isDoor = z > 0 && x == 0 && y < 2;
                    bool isWindow = y % 4 == 3 && x * z == 0;
                    bool isWall = fromCenter > radius - 1.1 && !isDoor && !isWindow;
                    plan.Put(new Vector3I(x, y, z), isWall ? RuinedHouse.PickBrick(rng) : BlockRegistry.AirId);
                }
                if (fromCenter <= TowerRadius)
                {
                    plan.PutSupport(new Vector3I(x, 0, z), Planks.GetId(), shape);
                }
                for (int layer = 0; layer < 4; layer++)
                {
                    if (fromCenter <= TowerRadius - layer)
                    {
                        plan.Put(new Vector3I(x, Height + layer, z), Roof.GetId());
                    }
                }
            }
        }
        DrawSails(plan, new Vector3I(0, Height - 2, 5), rng);
    }

    private void DrawSails(LandmarkPlan plan, Vector3I hub, RandomNumberGenerator rng)
    {
        for (int z = 2; z < hub.Z + 1; z++)
        {
            plan.Put(new Vector3I(0, hub.Y, z), BlockRegistry.LogId);
        }
        for (int turn = 0; turn < 4; turn++)
        {
            Vector2I outwards = new Vector2I[] { new Vector2I(1, 1), new Vector2I(-1, 1), new Vector2I(-1, -1), new Vector2I(1, -1) }[turn];
            int length = rng.Randf() > LostSailChance ? SailLength : rng.RandiRange(1, 4);
            for (int step = 1; step < length + 1; step++)
            {
                Vector3I beam = hub + new Vector3I(outwards.X * step, outwards.Y * step, 0);
                if (beam.Y < 1)
                    break;
                plan.Put(beam, BlockRegistry.LogId);
                if (step > 1)
                {
                    plan.Put(beam + new Vector3I(0, -outwards.X, 0), Planks.GetId());
                }
            }
        }
    }
}
