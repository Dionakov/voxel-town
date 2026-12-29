using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class BuildingBlocksTest
{
    /// <summary>The bed is inside a home that goes from (0, 0, 0) to (4, 4, 4).</summary>
    private static readonly Vector3I Bed = Vector3I.One;

    private BlockSketch _blocks = null!;
    private BuildingInspector _inspector = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _blocks = new BlockSketch();
        Fixtures fixtures = new(WorldEdits.None, _blocks.GetBlock);
        _inspector = new BuildingInspector(BuildingInspector.LoadTypes(), fixtures, _blocks);
        _blocks.BlockChanged += fixtures.OnBlockChanged;
        _blocks.BlockChanged += _inspector.OnBlockChanged;
        _blocks.FillNaturally(new Vector3I(-30, -1, -30), new Vector3I(30, 0, 30), "grass");
        _blocks.BuildHome(Bed);
    }

    [TestCase]
    public void ABareHomeIsItsWallsCornersAndFurniture()
    {
        IReadOnlySet<Vector3I> cells = FindConnected();
        AssertThat(cells.Count).IsEqual(5 * 5 * 5 - 3 * 3 * 3 + 4);
        AssertThat(cells).Contains(Vector3I.Zero, Bed, new Vector3I(4, 4, 4));
    }

    [TestCase]
    public void FollowsARoofAPorchAndASecondRoom()
    {
        Vector3I ridge = new(2, 6, 2);
        Vector3I porchPost = new(2, 1, -3);
        _blocks.Fill(new Vector3I(1, 5, 0), new Vector3I(3, 5, 4), "planks");
        _blocks.Set(ridge, "planks");
        _blocks.Fill(new Vector3I(2, 4, -3), new Vector3I(2, 4, -1), "planks");
        _blocks.Fill(porchPost, porchPost + 2 * Vector3I.Up, "log");
        _blocks.Fill(new Vector3I(5, 1, 1), new Vector3I(9, 4, 4), "stone_bricks");
        AssertThat(FindConnected()).Contains(ridge, porchPost, new Vector3I(9, 1, 4));
        AssertThat(new BuildingBlocks(_blocks).FindRoom(FindHome()).Contains(ridge)).IsFalse();
    }

    [TestCase]
    public void LeavesTheLandscapeAndTheRoadsOut()
    {
        _blocks.FillNaturally(new Vector3I(5, 1, 0), new Vector3I(5, 5, 0), "log");
        _blocks.FillNaturally(new Vector3I(-3, 1, 0), new Vector3I(-1, 5, 4), "stone");
        _blocks.Fill(new Vector3I(2, 0, -9), new Vector3I(2, 0, -1), "paving");
        _blocks.Set(new Vector3I(5, 0, 2), "dirt");
        AssertThat(FindConnected().Count).IsEqual(5 * 5 * 5 - 3 * 3 * 3 + 4);
    }

    [TestCase]
    public void LeavesScaffoldingOut()
    {
        Vector3I inside = new(2, 1, 2);
        Vector3I outside = new(5, 1, 0);
        _blocks.Fill(inside, inside + 2 * Vector3I.Up, "scaffolding");
        _blocks.Fill(outside, outside + 4 * Vector3I.Up, "scaffolding");
        IReadOnlySet<Vector3I> cells = FindConnected();
        AssertThat(cells.Contains(inside)).IsFalse();
        AssertThat(cells.Contains(outside)).IsFalse();
    }

    [TestCase]
    public void StopsAtTheHomeNextDoorButKeepsAWallTheyShare()
    {
        _blocks.BuildHome(Bed + 4 * Vector3I.Right);
        IReadOnlySet<Vector3I> cells = FindConnected();
        AssertThat(cells).Contains(new Vector3I(4, 2, 2));
        AssertThat(cells.Max(cell => cell.X)).IsEqual(4);
    }

    [TestCase]
    public void DoesNotFollowAFenceForever()
    {
        _blocks.Fill(new Vector3I(5, 1, 0), new Vector3I(29, 1, 0), "log");
        AssertThat(FindConnected().Max(cell => cell.X)).IsEqual(20);
    }

    [TestCase]
    public void ABlockOfThePorchLeadsToTheHome()
    {
        Vector3I porch = new(2, 4, -3);
        _blocks.Fill(porch, porch + 2 * Vector3I.Back, "planks");
        _blocks.Set(new Vector3I(12, 1, 2), "planks");
        AssertThat(FindBuildingOf(porch) == FindHome().Position).IsTrue();
        AssertThat(FindBuildingOf(Vector3I.Zero) == FindHome().Position).IsTrue();
        AssertThat(FindBuildingOf(new Vector3I(12, 1, 2)) == null).IsTrue();
    }

    private Vector3I? FindBuildingOf(Vector3I block) => new BuildingBlocks(_blocks).FindBuildingOf(block, _inspector.ListIn(BuildingBlocks.GetRange(block)))?.Position;

    private IReadOnlySet<Vector3I> FindConnected() =>
        new BuildingBlocks(_blocks).FindConnected(FindHome(), _inspector.ListNeighbors(FindHome()));

    private Building FindHome() => _inspector.FindAround(Bed)!;
}
