using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public partial class OldRoadPlacerTest
{
    public const int Reach = 7;
    public const int Length = 200;

    [TestCase]
    public void ARoadRunsBetweenTwoLandmarksButNotThroughThem()
    {
        OldRoadPlacer.Road road = new(LandmarkAt(0), LandmarkAt(Length));
        AssertThat(road.GetDistanceFromMiddle(new Vector2I(Reach - 1, 0))).IsEqual(double.PositiveInfinity);
        AssertThat(road.GetDistanceFromMiddle(new Vector2I(Length - Reach + 1, 0))).IsEqual(double.PositiveInfinity);
        for (int x = Reach; x < Length - Reach + 1; x++)
        {
            double closest = double.PositiveInfinity;
            for (int z = -(int)OldRoadPlacer.Bend - 1; z < (int)OldRoadPlacer.Bend + 2; z++)
            {
                closest = Mathf.Min(closest, road.GetDistanceFromMiddle(new Vector2I(x, z)));
            }
            AssertThat(closest).AppendFailureMessage($"x {x}").IsLess(OldRoadPlacer.HalfWidth);
        }
    }

    private static LandmarkPlan LandmarkAt(int x)
    {
        RuinedHouse landmark = new();
        landmark.Reach = Reach;
        return new LandmarkPlan(landmark, new Vector3I(x, 80, 0));
    }
}
