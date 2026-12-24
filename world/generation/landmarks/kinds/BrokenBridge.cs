using Godot;

namespace VoxelTown;

/// <summary>A stone bridge over a river, whose middle has fallen in: a place to cross, once repaired.</summary>
[Tool]
[GlobalClass]
public partial class BrokenBridge : Landmark
{
    public const int DeckHeight = Terrain.WaterLevel + 2;
    public const int PillarSpacing = 5;

    /// <summary>How high above the water the ground at both ends can be, in blocks.</summary>
    [Export]
    public int MaxBankHeight { get; set; } = 10;

    public override bool StandsInWater() => true;

    public override bool Fits(Vector2I column, TerrainShape shape) => FindAxis(column, shape) != Vector2I.Zero;

    public override void Draw(LandmarkPlan plan, SeededRandom rng, TerrainShape shape)
    {
        Vector2I center = new Vector2I(plan.Origin.X, plan.Origin.Z);
        Vector2I axis = FindAxis(center, shape);
        Vector2I across = new Vector2I(axis.Y, axis.X);
        int first = -GetBankDistance(center, -axis, shape);
        int last = GetBankDistance(center, axis, shape);
        int gapStart = rng.NextInt(first + 4, 0);
        int gapEnd = gapStart + rng.NextInt(3, 5);
        for (int along = first; along < last + 1; along++)
        {
            int fromGap = Mathf.Max(gapStart - along, along - gapEnd);
            for (int side = -2; side < 3; side++)
            {
                bool isEdge = Mathf.Abs(side) == 2;
                // The deck ends in a ragged line on both sides of the gap.
                if (fromGap < rng.NextInt(0, 1))
                    continue;
                Vector2I column = axis * along + across * side;
                Vector3I deck = new Vector3I(column.X, DeckHeight - 1 - plan.Origin.Y, column.Y);
                plan.Put(deck, RuinedHouse.PickBrick(rng));
                if (isEdge && rng.NextFraction() < 0.75)
                {
                    plan.Put(deck + Vector3I.Up, RuinedHouse.PickBrick(rng));
                }
                else if (!isEdge)
                {
                    plan.PutBox(deck + Vector3I.Up, deck + Vector3I.Up * 4, BlockId.Air);
                }
                if (Mathf.PosMod(along, PillarSpacing) == 0 && side != 0)
                {
                    plan.PutSupport(deck, RuinedHouse.PickBrick(rng), shape);
                }
            }
        }
    }

    /// <summary>
    /// The direction of the bridge across the river, along x or z. Zero if there aren't two low banks
    /// within reach in either direction.
    /// </summary>
    private Vector2I FindAxis(Vector2I column, TerrainShape shape)
    {
        foreach (Vector2I axis in new Vector2I[] { Vector2I.Right, Vector2I.Down })
        {
            int width = GetBankDistance(column, axis, shape) + GetBankDistance(column, -axis, shape);
            if (width >= 10 && width <= Reach * 2 && GetBankDistance(column, axis, shape) >= 5 && GetBankDistance(column, -axis, shape) >= 5)
                return axis;
        }
        return Vector2I.Zero;
    }

    /// <summary>How many blocks away the first dry ground is. More than reach * 2 if there is none.</summary>
    private int GetBankDistance(Vector2I column, Vector2I direction, TerrainShape shape)
    {
        for (int distance = 1; distance < Reach + 1; distance++)
        {
            Vector2I spot = column + direction * distance;
            int height = shape.GetSurfaceHeight(spot.X, spot.Y);
            if (height > Terrain.WaterLevel)
                return height <= Terrain.WaterLevel + MaxBankHeight ? distance : Reach * 3;
        }
        return Reach * 3;
    }
}
