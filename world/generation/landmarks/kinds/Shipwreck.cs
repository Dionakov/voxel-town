using Godot;

namespace VoxelTown;

/// <summary>A wooden ship sunk in a lake, its mast still above the water.</summary>
[Tool]
[GlobalClass]
public partial class Shipwreck : LakeLandmark
{
    public const int HalfLength = 9;
    public const double HalfWidth = 3.4;
    public const int HullHeight = 4;

    public override void Draw(LandmarkPlan plan, SeededRandom rng, TerrainShape _shape)
    {
        bool isAlongX = rng.NextFraction() < 0.5f;
        int planks = RuinedHouse.Planks.Id;
        for (int along = -HalfLength; along < HalfLength + 1; along++)
        {
            // Pointed at the bow, blunt at the stern.
            double bow = Mathf.Clamp(along / (double)HalfLength, 0.0, 1.0);
            int halfWidth = Rounding.RoundToInt(HalfWidth * Mathf.Sqrt(1.0 - bow * bow));
            for (int side = -halfWidth; side < halfWidth + 1; side++)
            {
                bool isHull = Mathf.Abs(side) == halfWidth || along == -HalfLength;
                for (int y = 0; y < HullHeight + 1; y++)
                {
                    if ((y == 0 || isHull) && rng.NextFraction() < 0.88)
                    {
                        plan.Put(Turn(new Vector3I(along, y, side), isAlongX), planks);
                    }
                }
                if (!isHull && Mathf.Abs(along) > 4 && rng.NextFraction() < 0.7)
                {
                    plan.Put(Turn(new Vector3I(along, HullHeight - 1, side), isAlongX), planks);
                }
            }
        }
        int mastHeight = Terrain.WaterLevel - plan.Origin.Y + rng.NextInt(4, 7);
        plan.PutBox(new Vector3I(0, 0, 0), new Vector3I(0, mastHeight, 0), BlockRegistry.LogId);
        for (int side = -3; side < 4; side++)
        {
            plan.Put(Turn(new Vector3I(0, mastHeight, side), isAlongX), BlockRegistry.LogId);
        }
    }

    public static Vector3I Turn(Vector3I offset, bool isAlongX) =>
        isAlongX ? offset : new Vector3I(offset.Z, offset.Y, offset.X);
}
