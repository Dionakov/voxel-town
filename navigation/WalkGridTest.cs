using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
public class WalkGridTest
{
    [TestCase]
    public void StandingNeedsGroundAndRoomForTheHead()
    {
        WalkGrid grid = new SketchedBlocks(1,
            " # ",
            "   ",
            "## ").Grid;
        AssertThat(grid.CanStand(new Vector3I(0, 1, 0))).IsTrue();
        AssertThat(grid.CanStand(new Vector3I(1, 1, 0))).AppendFailureMessage("no room for the head").IsFalse();
        AssertThat(grid.CanStand(new Vector3I(2, 1, 0))).AppendFailureMessage("no ground").IsFalse();
    }

    [TestCase]
    public void SwimmersStayAtTheSurface()
    {
        WalkGrid grid = new SketchedBlocks(1,
            " ",
            " ",
            "~",
            "~",
            "#").Grid;
        AssertThat(grid.CanStand(new Vector3I(0, 2, 0))).AppendFailureMessage("surface").IsTrue();
        AssertThat(grid.CanStand(new Vector3I(0, 1, 0))).AppendFailureMessage("under water").IsFalse();
        AssertThat(grid.CanStand(new Vector3I(0, 3, 0))).AppendFailureMessage("on the water").IsFalse();
    }

    [TestCase]
    public void AStepUpIsOneBlock()
    {
        WalkGrid grid = new SketchedBlocks(1,
            "     ",
            "     ",
            "   # ",
            " # # ",
            "#####").Grid;
        AssertThat(grid.CanStep(new Vector3I(0, 1, 0), new Vector3I(1, 2, 0))).IsTrue();
        AssertThat(grid.CanStep(new Vector3I(2, 1, 0), new Vector3I(3, 3, 0))).IsFalse();
    }

    [TestCase]
    public void AStepUpNeedsRoomToJump()
    {
        WalkGrid grid = new SketchedBlocks(1,
            "# ",
            "  ",
            " #",
            "##").Grid;
        AssertThat(grid.CanStep(new Vector3I(0, 1, 0), new Vector3I(1, 2, 0))).IsFalse();
    }

    [TestCase]
    public void ADropIsThreeBlocksAtMost()
    {
        SketchedBlocks blocks = new(1,
            "  ",
            "  ",
            "# ",
            "# ",
            "# ",
            "##");
        Vector3I top = new(0, 4, 0);
        AssertThat(blocks.Grid.CanStep(top, new Vector3I(1, 1, 0))).IsTrue();
        blocks.Set(new Vector3I(1, 0, 0), ' ');
        blocks.Set(new Vector3I(1, -1, 0), '#');
        AssertThat(blocks.Grid.ListSteps(top).Any()).AppendFailureMessage("4 blocks deep").IsFalse();
    }

    [TestCase]
    public void DiagonalStepsDoNotCutCorners()
    {
        SketchedBlocks blocks = new(2,
            "  ",
            "  ",
            "##");
        Vector3I from = new(0, 1, 0);
        Vector3I to = new(1, 1, 1);
        AssertThat(blocks.Grid.CanStep(from, to)).IsTrue();
        blocks.Set(new Vector3I(1, 1, 0), '#');
        AssertThat(blocks.Grid.CanStep(from, to)).AppendFailureMessage("a wall at the corner").IsFalse();
    }

    [TestCase]
    public void SwimmersClimbOutOntoTheBank()
    {
        WalkGrid grid = new SketchedBlocks(1,
            "  ",
            "  ",
            "~#",
            "##").Grid;
        AssertThat(grid.CanStep(new Vector3I(0, 1, 0), new Vector3I(1, 2, 0))).IsTrue();
        AssertThat(grid.CanStep(new Vector3I(1, 2, 0), new Vector3I(0, 1, 0))).IsTrue();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void ADoorStopsThoseWhoCannotOpenIt()
    {
        BlockSketch blocks = new();
        Vector3I bed = new(1, 1, 1);
        blocks.BuildHome(bed);
        Vector3I door = bed + new Vector3I(1, 0, -1);
        AssertThat(WalkGrid.Over(blocks).CanStand(door)).IsTrue();
        AssertThat(WalkGrid.Over(blocks, canOpenDoors: false).CanStand(door)).IsFalse();
    }

    [TestCase]
    [RequireGodotRuntime]
    public void ACornerBehindFurnitureHasNoWayOut()
    {
        BlockSketch blocks = new();
        blocks.Fill(new Vector3I(-10, 0, -10), new Vector3I(10, 0, 10), "grass");
        Vector3I corner = new(0, 1, 0);
        blocks.Fill(corner + new Vector3I(-1, 0, -1), corner + new Vector3I(-1, 1, 1), "planks");
        blocks.Fill(corner + new Vector3I(0, 0, -1), corner + new Vector3I(1, 1, -1), "planks");
        blocks.Fill(corner + new Vector3I(0, 0, 1), corner + new Vector3I(0, 1, 1), "cupboard");
        WalkGrid grid = WalkGrid.Over(blocks);
        AssertThat(grid.HasWayOut(corner)).IsTrue();
        blocks.Fill(corner + new Vector3I(1, 0, 0), corner + new Vector3I(1, 1, 0), "cupboard");
        AssertThat(grid.HasWayOut(corner)).IsFalse();
    }
}
