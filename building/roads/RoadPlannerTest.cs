using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class RoadPlannerTest
{
    private static readonly Vector3I Start = new(0, 0, 0);
    private static readonly Vector3I End = new(40, 0, 0);

    private BlockSketch _blocks = null!;
    private RoadPlanner _planner = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _blocks = new BlockSketch();
        _blocks.FillNaturally(new Vector3I(-5, -1, -10), new Vector3I(45, 0, 10), "grass");
        _planner = new RoadPlanner(RoadKind.Paved, _blocks, WalkGrid.Over(_blocks));
    }

    [TestCase]
    public void ARoadIsPavedInPartsFromOneEndToTheOther()
    {
        IReadOnlyList<ConstructionSite> road = Plan(Start, End)!;
        List<Vector3I> cells = ListPaved(road);
        AssertThat(road.Count).IsEqual(2);
        AssertThat(cells).Contains(Start, End);
        AssertThat(cells.Distinct().Count()).IsEqual(cells.Count);
        AssertThat(cells.Count).IsBetween(82, 84);
    }

    [TestCase]
    public void AWideRoadHasTheWayInItsMiddle()
    {
        _planner = new RoadPlanner(RoadKind.Paved with { Width = 5 }, _blocks, WalkGrid.Over(_blocks));
        List<Vector3I> cells = ListPaved(Plan(Start, End)!);
        AssertThat(cells.Where(cell => cell.X == 20).Select(cell => cell.Z).Order()).ContainsExactly(-2, -1, 0, 1, 2);
    }

    [TestCase]
    public void AWideRoadFollowsTheGroundToTheSide()
    {
        _blocks.FillNaturally(new Vector3I(-5, 1, 1), new Vector3I(45, 1, 10), "grass");
        _planner = new RoadPlanner(RoadKind.Paved with { Width = 5 }, _blocks, WalkGrid.Over(_blocks));
        List<Vector3I> cells = ListPaved(Plan(Start, End)!).Where(cell => cell.X == 20).OrderBy(cell => cell.Z).ToList();
        AssertThat(cells.Select(cell => cell.Y)).ContainsExactly(0, 0, 0, 1, 1);
    }

    [TestCase]
    public void ItGoesAroundAPondAndHouses()
    {
        _blocks.Fill(new Vector3I(10, 0, -10), new Vector3I(16, 0, 5), "water");
        _blocks.Fill(new Vector3I(20, 1, -5), new Vector3I(24, 4, 10), "planks");
        List<Vector3I> cells = ListPaved(Plan(Start, End)!);
        AssertThat(cells.Any(cell => cell.X == 11 && cell.Z > 5)).IsTrue();
        AssertThat(cells.Any(cell => cell.X == 22 && cell.Z < -5)).IsTrue();
        AssertThat(cells.All(cell => _blocks.GetKey(cell) == "grass")).IsTrue();
    }

    [TestCase]
    public void ABridgeCrossesARiverOnce()
    {
        FillRiver();
        List<Vector3I> planks = ListBlocks(Plan(Start, End)!, RoadGround.BridgeKey);
        AssertThat(planks.Count).IsEqual(12);
        AssertThat(planks.All(cell => _blocks.GetKey(cell) == "water")).IsTrue();
        AssertThat(ListPaved(Plan(Start, End)!).Any(cell => cell.X is >= 10 and <= 15)).IsFalse();
        foreach (Vector3I cell in planks)
        {
            _blocks.Set(cell, "planks");
        }
        AssertThat(ListBlocks(Plan(Start, End)!, RoadGround.BridgeKey).Count).IsEqual(0);
    }

    [TestCase]
    public void RailsLieOnTheirBridge()
    {
        FillRiver();
        IReadOnlyList<ConstructionSite> rails = new RoadPlanner(RoadKind.Railway, _blocks, WalkGrid.Over(_blocks)).Plan(Start, End, [])!;
        List<Vector3I> planks = ListBlocks(rails, RoadGround.BridgeKey);
        AssertThat(planks.Count).IsEqual(6);
        AssertThat(ListBlocks(rails, Rails.BlockKey)).Contains(planks.Select(cell => cell + Vector3I.Up).ToArray());
    }

    [TestCase]
    public void ARoadDoesntCrossAHouseOfPlanks()
    {
        _blocks.Fill(new Vector3I(10, 0, -10), new Vector3I(15, 0, 10), "planks");
        AssertThat(Plan(Start, End) == null).IsTrue();
    }

    [TestCase]
    public void ItUsesARoadThatIsThere()
    {
        _blocks.Fill(new Vector3I(0, 0, 0), new Vector3I(20, 0, 1), RoadKind.Paved.BlockKey);
        AssertThat(ListPaved(Plan(Start, End)!).Min(cell => cell.X)).IsGreater(19);
        AssertThat(Plan(Start, new Vector3I(19, 0, 0))!.Count).IsEqual(0);
    }

    [TestCase]
    public void ThereIsNoRoadUpACliff()
    {
        _blocks.Fill(new Vector3I(10, 0, -10), new Vector3I(45, 2, 10), "stone");
        AssertThat(Plan(Start, End + 2 * Vector3I.Up) == null).IsTrue();
    }

    [TestCase]
    public void ALongRoadIsFoundToo()
    {
        _blocks.FillNaturally(new Vector3I(-120, 0, -120), new Vector3I(120, 0, 120), "grass");
        Vector3I corner = new(110, 0, 110);
        AssertThat(ListPaved(Plan(-corner, corner)!)).Contains(-corner, corner);
    }

    [TestCase]
    public void AStepUpIsPavedToo()
    {
        _blocks.Fill(new Vector3I(10, 1, -10), new Vector3I(45, 1, 10), "grass");
        List<Vector3I> cells = ListPaved(Plan(Start, End + Vector3I.Up)!);
        AssertThat(cells.Where(cell => cell.X >= 10).All(cell => cell.Y == 1)).IsTrue();
        AssertThat(cells.Where(cell => cell.X < 10).All(cell => cell.Y == 0)).IsTrue();
    }

    [TestCase]
    public void ItGoesAroundPlannedBuildingsAndJoinsPlannedRoads()
    {
        Dictionary<Vector3I, BlockType> walls = new BlockBox(Vector3I.Zero, new Vector3I(3, 3, 15)).Cells.ToDictionary(cell => cell, _ => BlockRegistry.GetByKey("planks"));
        ConstructionSite building = new(new Vector3I(10, 0, -10), new BuildingDesign("Hall", "bed", new Vector3I(4, 4, 16), Depth: 1, walls));
        List<ConstructionSite> sites = [building, .. Plan(Start, End, building)!];
        AssertThat(ListPaved(sites).Any(cell => building.Find(cell) != null)).IsFalse();
        AssertThat(Plan(Start, End, [.. sites])!.Count).IsEqual(0);
        AssertThat(ListPaved(Plan(new Vector3I(30, 0, 8), End, [.. sites])!).Count).IsLess(24);
    }

    [TestCase]
    public void ItLeadsToAHouseThatIsClicked()
    {
        Vector3I bed = new(30, 1, 0);
        _blocks.BuildHome(bed);
        AssertThat(ListPaved(Plan(Start, bed)!).Max(cell => cell.X)).IsBetween(25, 30);
        Vector3I roof = Enumerable.Range(1, 8).Select(height => bed + height * Vector3I.Up).Last(cell => _blocks.GetKey(cell) != "air");
        AssertThat(ListPaved(Plan(Start, roof)!).Max(cell => cell.X)).IsBetween(25, 30);
    }

    [TestCase]
    public void FieldsAreLeftAlone()
    {
        _blocks.Fill(new Vector3I(10, 1, -10), new Vector3I(14, 1, 5), "oak_seedling");
        AssertThat(ListPaved(Plan(Start, End)!).Where(cell => cell.X is >= 10 and <= 14).All(cell => cell.Z > 5)).IsTrue();
    }

    [TestCase]
    public void RailsLeadFromChestToChestAndKeepAwayFromOthers()
    {
        foreach (Vector3I chest in new[] { new Vector3I(0, 1, 0), new Vector3I(20, 1, 1), new Vector3I(40, 1, 0) })
        {
            _blocks.Set(chest, Chests.BlockKey);
        }
        _blocks.Fill(new Vector3I(30, 0, -10), new Vector3I(31, 0, 10), RoadKind.Paved.BlockKey);
        List<Vector3I> rails = ListRails(new Vector3I(0, 1, 0), new Vector3I(40, 1, 0));
        AssertThat(rails).Contains(new Vector3I(1, 1, 0), new Vector3I(39, 1, 0));
        AssertThat(rails.All(cell => cell.Y == 1 && (cell - new Vector3I(20, 1, 1)).LengthSquared() > 1)).IsTrue();
        AssertThat(rails.Zip(rails.Skip(1)).All(pair => (pair.Second - pair.First).LengthSquared() == 1)).IsTrue();
    }

    [TestCase]
    public void RailsStartBesideTheMinecart()
    {
        Vector3I minecart = new(1, 1, 0);
        _blocks.Set(minecart, Rails.MinecartKey);
        AssertThat(ListRails(minecart + Vector3I.Down, End)).Contains(minecart + Vector3I.Right);
    }

    [TestCase]
    public void RailsEndAtTheHeightOfTheChest()
    {
        Vector3I chest = new(40, 1, 0);
        _blocks.Set(chest, Chests.BlockKey);
        _blocks.Set(chest + Vector3I.Left, "grass");
        List<Vector3I> rails = ListRails(Start, chest);
        AssertThat(rails.Any(cell => cell.Y == chest.Y && (cell - chest).LengthSquared() == 1)).IsTrue();
    }

    [TestCase]
    public void RailsLeadToAChestOnAFloor()
    {
        Vector3I chest = new(30, 1, 0);
        _blocks.Fill(chest + new Vector3I(-3, -1, -3), chest + new Vector3I(3, -1, 3), "planks");
        _blocks.Set(chest, Chests.BlockKey);
        AssertThat(ListRails(Start, chest).Any(cell => cell.Y == chest.Y && (cell - chest).LengthSquared() == 1)).IsTrue();
    }

    [TestCase]
    public void ARoadCrossesPlannedRails()
    {
        _blocks.FillNaturally(new Vector3I(12, 1, 0), new Vector3I(12, 1, 0), "tall_grass");
        IReadOnlyList<ConstructionSite> rails = new RoadPlanner(RoadKind.Railway, _blocks, WalkGrid.Over(_blocks)).Plan(Start, End, [])!;
        List<Vector3I> road = ListPaved(Plan(new Vector3I(12, 0, 8), new Vector3I(12, 0, -8), [.. rails])!);
        AssertThat(road.Count).IsBetween(34, 40);
        AssertThat(road.Any(cell => cell == new Vector3I(12, 0, 0))).IsFalse();
    }

    [TestCase]
    public void ATunnelGoesThroughAHillThatIsTooSteep()
    {
        PutHill(height: 6);
        IReadOnlyList<ConstructionSite> road = Plan(Start, End)!;
        List<Vector3I> dug = ListBlocks(road, "air");
        AssertThat(ListPaved(road).All(cell => cell.Y == 0)).IsTrue();
        AssertThat(dug).Contains(new Vector3I(12, 1, 0), new Vector3I(12, 2, 0));
        AssertThat(dug.All(cell => cell.Y is 1 or 2)).IsTrue();
        AssertThat(dug.Count).IsEqual(2 * 2 * 6);
    }

    [TestCase]
    public void ARoadGoesAroundAHillWhenThatIsShort()
    {
        _blocks.FillNaturally(new Vector3I(10, 1, -3), new Vector3I(15, 6, 3), "stone");
        AssertThat(ListBlocks(Plan(Start, End)!, "air").Count).IsEqual(0);
    }

    [TestCase]
    public void NoTunnelGoesThroughWhatPeopleBuiltOrOre()
    {
        foreach (string block in new[] { "stone_bricks", "node_iron_pure" })
        {
            PutHill(height: 6);
            _blocks.FillNaturally(new Vector3I(12, 1, -10), new Vector3I(12, 6, 10), block);
            AssertThat(Plan(Start, End) == null).IsTrue();
        }
        PutHill(height: 6);
        _blocks.Fill(new Vector3I(12, 1, -10), new Vector3I(12, 6, 10), "stone");
        AssertThat(Plan(Start, End) == null).IsTrue();
    }

    [TestCase]
    public void NoTunnelLetsWaterIn()
    {
        PutHill(height: 6);
        _blocks.FillNaturally(new Vector3I(12, 1, -10), new Vector3I(12, 3, 10), "water");
        AssertThat(Plan(Start, End) == null).IsTrue();
    }

    [TestCase]
    public void ARoadIsCutIntoTheEdgeOfAStep()
    {
        _blocks.FillNaturally(new Vector3I(10, 1, -10), new Vector3I(45, 2, 10), "stone");
        IReadOnlyList<ConstructionSite> road = Plan(Start, End + 2 * Vector3I.Up)!;
        List<Vector3I> dug = ListBlocks(road, "air");
        AssertThat(dug.Count).IsGreater(0);
        AssertThat(ListPaved(road).Any(dug.Contains)).IsFalse();
    }

    private List<Vector3I> ListRails(Vector3I from, Vector3I to) =>
        new RoadPlanner(RoadKind.Railway, _blocks, WalkGrid.Over(_blocks)).Plan(from, to, [])!
            .SelectMany(site => site.Cells)
            .Where(entry => entry.Value.Key == Rails.BlockKey)
            .Select(entry => entry.Key)
            .ToList();

    private IReadOnlyList<ConstructionSite>? Plan(Vector3I from, Vector3I to, params ConstructionSite[] sites) => _planner.Plan(from, to, sites);

    /// <summary>Creates a hill 6 blocks wide across the way.</summary>
    private void PutHill(int height) => _blocks.FillNaturally(new Vector3I(10, 1, -10), new Vector3I(15, height, 10), "stone");

    /// <summary>Creates a river 6 blocks wide across the way.</summary>
    private void FillRiver() => _blocks.FillNaturally(new Vector3I(10, -1, -10), new Vector3I(15, 0, 10), "water");

    private static List<Vector3I> ListPaved(IEnumerable<ConstructionSite> sites) => ListBlocks(sites, RoadKind.Paved.BlockKey);

    private static List<Vector3I> ListBlocks(IEnumerable<ConstructionSite> sites, StringName key) =>
        sites.SelectMany(site => site.Cells).Where(entry => entry.Value.Key == key).Select(entry => entry.Key).ToList();
}
