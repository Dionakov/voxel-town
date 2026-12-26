using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
public class WalkerTest
{
    private const double Tick = 1.0 / 60.0;

    [TestCase]
    public void WalkingTakesTheTimeOfTheDistance()
    {
        Walker walker = StartWalking(FlatGround(), new Vector3I(0, 1, 0), new Vector3I(6, 1, 0));
        double seconds = WalkUntilArrived(walker);
        AssertThat(walker.Cell).IsEqual(new Vector3I(6, 1, 0));
        AssertThat(seconds).IsEqualApprox(6.0 / new WalkerSpeeds().Walk, 0.3);
    }

    [TestCase]
    public void ARoadIsFaster()
    {
        Walker walker = StartWalking(new SketchedBlocks(1, "       ", "======="), new Vector3I(0, 1, 0), new Vector3I(6, 1, 0));
        AssertThat(WalkUntilArrived(walker)).IsEqualApprox(6.0 / (new WalkerSpeeds().Walk * SketchedBlocks.RoadSpeedRatio), 0.3);
    }

    [TestCase]
    public void WalkedDistanceTotalSumsHorizontalMovements()
    {
        SketchedBlocks blocks = FlatGround();
        blocks.Set(new Vector3I(6, 1, 0), '#');
        Walker walker = StartWalking(blocks, new Vector3I(0, 1, 0), new Vector3I(6, 2, 0));
        WalkUntilArrived(walker);
        AssertThat(walker.WalkedDistanceTotal).IsEqualApprox(6.0, 0.01);
    }

    [TestCase]
    public void PutAtDoesNotUpdateWalkedDistanceTotal()
    {
        Walker walker = StartWalking(FlatGround(), new Vector3I(0, 1, 0), new Vector3I(6, 1, 0));
        walker.PutAt(new Vector3I(6, 1, 0));
        AssertThat(walker.WalkedDistanceTotal).IsEqual(0.0);
    }

    [TestCase]
    public void StepsAreClimbedAndDropsAreFallenDown()
    {
        SketchedBlocks blocks = new(1,
            "     ",
            "     ",
            "  #  ",
            " ##  ",
            "#####");
        Walker walker = StartWalking(blocks, new Vector3I(0, 1, 0), new Vector3I(4, 1, 0));
        WalkUntilArrived(walker);
        AssertThat(walker.Cell).IsEqual(new Vector3I(4, 1, 0));
    }

    [TestCase]
    public void StepsAreClimbedWhenTimeGoesFaster()
    {
        SketchedBlocks blocks = new(1,
            "    ",
            "    ",
            "  ##",
            "####");
        Walker walker = StartWalking(blocks, new Vector3I(0, 1, 0), new Vector3I(3, 2, 0));
        for (int tick = 0; tick < 100; tick++)
        {
            TickOnce(walker, 6.0 * Tick);
        }
        AssertThat(walker.Cell).IsEqual(new Vector3I(3, 2, 0));
    }

    [TestCase]
    public void TheBodyNeverEntersABlock()
    {
        SketchedBlocks blocks = new(1,
            "      ",
            "      ",
            "  #   ",
            " ## ~ ",
            "######");
        Walker walker = StartWalking(blocks, new Vector3I(0, 1, 0), new Vector3I(5, 1, 0));
        while (walker.Destination != null)
        {
            TickOnce(walker);
            AssertThat(blocks.Grid.IsSolid(walker.Cell)).AppendFailureMessage($"at {walker.Position}").IsFalse();
        }
        AssertThat(walker.Cell).IsEqual(new Vector3I(5, 1, 0));
    }

    [TestCase]
    public void WaterIsSwumAcross()
    {
        SketchedBlocks blocks = new(1,
            "     ",
            "     ",
            "#~~~#",
            "#~~~#",
            "#####");
        Walker walker = StartWalking(blocks, new Vector3I(0, 3, 0), new Vector3I(4, 3, 0));
        WalkUntilArrived(walker);
        AssertThat(walker.Cell).IsEqual(new Vector3I(4, 3, 0));
    }

    [TestCase]
    public void ABlockPlacedInTheWayIsWalkedAround()
    {
        SketchedBlocks blocks = FlatGround();
        Vector3I goal = new(6, 1, 0);
        Walker walker = StartWalking(blocks, new Vector3I(0, 1, 0), goal);
        TickFor(walker, seconds: 0.5);
        PlaceWall(blocks, new Vector3I(4, 1, 0));
        WalkUntilArrived(walker);
        AssertThat(walker.Cell).IsEqual(goal);
    }

    [TestCase]
    public void AWayThatIsClosedIsGivenUp()
    {
        SketchedBlocks blocks = FlatGround();
        Walker walker = StartWalking(blocks, new Vector3I(0, 1, 0), new Vector3I(6, 1, 0));
        TickFor(walker, seconds: 0.5);
        for (int z = 0; z < 3; z++)
        {
            PlaceWall(blocks, new Vector3I(4, 1, z));
        }
        WalkUntilArrived(walker);
        AssertThat(walker.Cell.X).IsLess(4);
    }

    [TestCase]
    public void WithoutGroundTheWalkerFallsThenGoesOn()
    {
        SketchedBlocks blocks = new(1,
            "    ",
            "    ",
            "### ",
            "    ",
            "####");
        Walker walker = StartWalking(blocks, new Vector3I(0, 3, 0), new Vector3I(3, 1, 0));
        TickFor(walker, seconds: 0.5);
        blocks.Set(new Vector3I(1, 2, 0), ' ');
        blocks.Set(new Vector3I(2, 2, 0), ' ');
        WalkUntilArrived(walker);
        AssertThat(walker.Cell).IsEqual(new Vector3I(3, 1, 0));
    }

    [TestCase]
    public void AWalkerUnderWaterRisesToTheSurface()
    {
        SketchedBlocks blocks = new(1, " ", " ", "~", "~", "~", "#");
        Walker walker = CreateWalker(blocks, new Vector3I(0, 1, 0));
        TickFor(walker, seconds: 3.0);
        AssertThat(walker.Cell).IsEqual(new Vector3I(0, 3, 0));
        AssertThat(walker.IsStanding).IsTrue();
    }

    [TestCase]
    public void AWalkerInsideABlockIsLiftedOnTop()
    {
        SketchedBlocks blocks = FlatGround();
        Walker walker = CreateWalker(blocks, new Vector3I(2, 1, 0));
        PlaceWall(blocks, new Vector3I(2, 1, 0));
        TickFor(walker, seconds: 0.5);
        AssertThat(walker.Cell).IsEqual(new Vector3I(2, 3, 0));
    }

    /// <summary>7 blocks along x and 3 along z. Feet are at y = 1.</summary>
    private static SketchedBlocks FlatGround() => new(3, "       ", "#######");

    private static void PlaceWall(SketchedBlocks blocks, Vector3I cell)
    {
        blocks.Set(cell, '#');
        blocks.Set(cell + Vector3I.Up, '#');
    }

    private static Walker CreateWalker(SketchedBlocks blocks, Vector3I start) =>
        new(blocks.Grid, new Pathfinder(blocks.Grid), new WalkerSpeeds(), start, 0.0);

    [TestCase]
    public void ASearchInSmallPartsLeadsThere()
    {
        Walker walker = StartWalking(FlatGround(), new Vector3I(0, 1, 0), new Vector3I(6, 1, 0));
        AssertThat(walker.FindPath(maxCells: 1)).IsEqual(1);
        AssertThat(walker.NeedsPath).IsTrue();
        WalkUntilArrived(walker);
        AssertThat(walker.Cell).IsEqual(new Vector3I(6, 1, 0));
    }

    [TestCase]
    public void ANewOrderForgetsTheOldSearch()
    {
        Walker walker = StartWalking(FlatGround(), new Vector3I(0, 1, 0), new Vector3I(6, 1, 0));
        walker.FindPath(maxCells: 1);
        walker.GoTo(new Vector3I(3, 1, 0));
        WalkUntilArrived(walker);
        AssertThat(walker.Cell).IsEqual(new Vector3I(3, 1, 0));
    }

    private static Walker StartWalking(SketchedBlocks blocks, Vector3I start, Vector3I destination)
    {
        Walker walker = CreateWalker(blocks, start);
        walker.GoTo(destination);
        return walker;
    }

    private static void TickOnce(Walker walker, double delta = Tick)
    {
        if (walker.NeedsPath)
        {
            walker.FindPath();
        }
        walker.Tick(delta);
    }

    private static void TickFor(Walker walker, double seconds)
    {
        for (int tick = 0; tick < seconds / Tick; tick++)
        {
            TickOnce(walker);
        }
    }

    /// <summary>Returns the seconds it took. Also ends when the walker gives up.</summary>
    private static double WalkUntilArrived(Walker walker)
    {
        const double timeout = 30.0;
        double seconds = 0.0;
        while (walker.Destination != null && seconds < timeout)
        {
            TickOnce(walker);
            seconds += Tick;
        }
        AssertThat(seconds).AppendFailureMessage($"stuck at {walker.Position}").IsLess(timeout);
        return seconds;
    }
}
