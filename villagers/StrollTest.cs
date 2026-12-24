using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
public class StrollTest
{
    private const ulong Seed = 7;

    [TestCase]
    public void WalksStayAroundTheCenter()
    {
        Vector3I center = new(100, 1, 100);
        List<Vector3I> destinations = ListDestinations(new WalkGrid(cell => cell.Y == 0, _ => false, _ => 1.0), center);
        AssertThat(destinations.Distinct().Count()).IsGreater(10);
        AssertThat(destinations.All(cell => IsWithin(Stroll.Radius, cell - center))).IsTrue();
    }

    [TestCase]
    public void PausesSeparateTheWalks()
    {
        Stroll stroll = CreateStroll(new WalkGrid(cell => cell.Y == 0, _ => false, _ => 1.0), new Vector3I(0, 1, 0));
        while (stroll.Tick(new Vector3I(0, 1, 0), 0.1) == null)
        {
        }
        AssertThat(stroll.Tick(new Vector3I(0, 1, 0), 0.1) == null).IsTrue();
    }

    [TestCase]
    public void PitsAndWaterAreNotVisited()
    {
        // Ground where x is negative, then a pit 3 blocks deep that is 4 blocks wide, then water.
        WalkGrid grid = new(
            cell => cell.Y <= (cell.X < 0 ? 0 : -3),
            cell => cell.X >= 4 && cell.Y > -3 && cell.Y <= 0,
            _ => 1.0);
        List<Vector3I> destinations = ListDestinations(grid, new Vector3I(-1, 1, 0));
        AssertThat(destinations.Count).IsGreater(0);
        AssertThat(destinations.All(cell => cell.X < 0)).IsTrue();
    }

    private static List<Vector3I> ListDestinations(WalkGrid grid, Vector3I center)
    {
        const double longerThanAnyPause = 10.0;
        Stroll stroll = CreateStroll(grid, center);
        return Enumerable.Range(0, 60)
            .Select(_ => stroll.Tick(center, longerThanAnyPause))
            .OfType<Vector3I>()
            .ToList();
    }

    private static Stroll CreateStroll(WalkGrid grid, Vector3I center) =>
        new(grid, new Pathfinder(grid), new SeededRandom(Seed), center);

    private static bool IsWithin(int radius, Vector3I offset) =>
        Mathf.Abs(offset.X) <= radius && Mathf.Abs(offset.Z) <= radius;
}
