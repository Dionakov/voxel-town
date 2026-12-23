using Godot;

namespace VoxelTown;

/// <summary>A gallery dug into a hillside, held up by wooden frames, down to an ore node left behind.</summary>
[Tool]
[GlobalClass]
public partial class AbandonedMine : Landmark
{
    public static readonly Vector2I[] Directions = [Vector2I.Left, Vector2I.Right, Vector2I.Up, Vector2I.Down];
    public static readonly BlockType Rubble = GD.Load<BlockType>("res://blocks/data/gravel.tres");
    public static readonly BlockType Planks = GD.Load<BlockType>("res://blocks/data/planks.tres");
    public const int FloorBlocksPerStepDown = 3;
    public const int BlocksBetweenFrames = 4;
    public const int GalleryLength = 18;
    public const int RoomHalfWidth = 3;
    public const int RoomHeight = 4;
    public const double RubbleChance = 0.12;

    /// <summary>How much the hill must rise from the entrance to above the room.</summary>
    [Export]
    public int LeastRise { get; set; } = 7;

    public override bool Fits(Vector2I column, TerrainShape shape)
    {
        int ground = shape.GetSurfaceHeight(column.X, column.Y);
        if (ground <= Terrain.WaterLevel + 1 || ground > HighestGround)
            return false;
        Vector2I direction = GetUphill(column, shape);
        for (int distance = 6; distance < Reach + 1; distance += 3)
        {
            Vector2I above = column + direction * distance;
            int riseNeeded = Mathf.Min(LeastRise, 3 + distance / 3);
            if (shape.GetSurfaceHeight(above.X, above.Y) - ground < riseNeeded)
                return false;
        }
        Vector2I front = column - direction * 4;
        return Mathf.Abs(shape.GetSurfaceHeight(front.X, front.Y) - ground) <= 2;
    }

    public override void Draw(LandmarkPlan plan, RandomNumberGenerator rng, TerrainShape shape)
    {
        Vector2I direction = GetUphill(new Vector2I(plan.Origin.X, plan.Origin.Z), shape);
        for (int distance = -1; distance < GalleryLength; distance++)
        {
            int floorY = GetFloor(distance);
            bool hasFrame = Mathf.PosMod(distance, BlocksBetweenFrames) == 0;
            for (int side = -2; side < 3; side++)
            {
                Vector3I spot = ToOffset(direction, distance, side, floorY);
                if (Mathf.Abs(side) < 2)
                {
                    plan.PutBox(spot, spot + Vector3I.Up * 2, BlockRegistry.AirId);
                    plan.Put(spot + Vector3I.Down, Rubble.GetId());
                    if (Mathf.Abs(side) == 1 && rng.Randf() < RubbleChance)
                    {
                        plan.Put(spot, Rubble.GetId());
                    }
                }
                else if (hasFrame)
                {
                    plan.PutSupport(spot, BlockRegistry.LogId, shape);
                    plan.PutBox(spot, spot + Vector3I.Up * 2, BlockRegistry.LogId);
                }
                if (hasFrame)
                {
                    plan.Put(spot + Vector3I.Up * 3, Planks.GetId());
                }
            }
        }
        DrawRoom(plan, direction, rng);
    }

    private void DrawRoom(LandmarkPlan plan, Vector2I direction, RandomNumberGenerator rng)
    {
        int floorY = GetFloor(GalleryLength);
        for (int distance = GalleryLength; distance < Reach; distance++)
        {
            for (int side = -RoomHalfWidth; side < RoomHalfWidth + 1; side++)
            {
                Vector3I spot = ToOffset(direction, distance, side, floorY);
                plan.PutBox(spot, spot + Vector3I.Up * (RoomHeight - 1), BlockRegistry.AirId);
                plan.Put(spot + Vector3I.Down, Rubble.GetId());
                bool isCorner = Mathf.Abs(side) == RoomHalfWidth && (distance == GalleryLength || distance == Reach - 1);
                if (isCorner)
                {
                    plan.PutBox(spot, spot + Vector3I.Up * (RoomHeight - 1), BlockRegistry.LogId);
                }
                else if (Mathf.Abs(side) == RoomHalfWidth && rng.Randf() < RubbleChance)
                {
                    plan.Put(spot, Rubble.GetId());
                }
            }
        }
        plan.NodeAnchors.Add(plan.Origin + ToOffset(direction, (GalleryLength + Reach) / 2, 0, floorY - 1));
    }

    private static int GetFloor(int distance)
    {
        return -Mathf.Max(distance, 0) / FloorBlocksPerStepDown;
    }

    private static Vector3I ToOffset(Vector2I direction, int distance, int side, int y)
    {
        Vector2I column = direction * distance + new Vector2I(-direction.Y, direction.X) * side;
        return new Vector3I(column.X, y, column.Y);
    }

    private Vector2I GetUphill(Vector2I column, TerrainShape shape)
    {
        Vector2I best = Directions[0];
        int highest = 0;
        foreach (Vector2I direction in Directions)
        {
            Vector2I above = column + direction * 9;
            int height = shape.GetSurfaceHeight(above.X, above.Y);
            if (height > highest)
            {
                highest = height;
                best = direction;
            }
        }
        return best;
    }
}
