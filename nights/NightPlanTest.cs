using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class NightPlanTest
{
    private static readonly Vector3I Center = new(10, 1, 20);

    [TestCase(0, 0)]
    [TestCase(1, 1)]
    [TestCase(3, 1)]
    [TestCase(4, 2)]
    [TestCase(8, 4)]
    [TestCase(12, 6)]
    [TestCase(20, 10)]
    [TestCase(100, 10)]
    public void MoreRaccoonsComeToALargerTown(int villagers, int expected) =>
        AssertThat(NightPlan.Make(day: 3, Center, villagers).RaccoonCount).IsEqual(expected);

    [TestCase]
    public void TheSideChangesFromNightToNightButNotDuringTheDay()
    {
        AssertThat(NightPlan.Make(day: 3, Center, 4).Side).IsEqual(NightPlan.Make(day: 3, Center, 8).Side);
        AssertThat(Enumerable.Range(1, 30).Select(day => NightPlan.Make(day, Center, 4).SideName).Distinct()).HasSize(4);
    }
}
