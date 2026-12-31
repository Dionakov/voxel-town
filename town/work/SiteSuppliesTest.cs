using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class SiteSuppliesTest
{
    private TestTown _town = null!;

    [BeforeTest]
    public void BeforeTest() => _town = new TestTown();

    [AfterTest]
    public void AfterTest() => _town.Free();

    [TestCase]
    public void SortsThePiecesByWhereTheyWillComeFrom()
    {
        PlaceBench();
        _town.AddWorker(Jobs.Builder);
        _town.Give("timber_wall", 12);
        _town.Give("log", 10);
        _town.Give("clay", 5);
        AssertThat(Describe("timber_wall", 40)).ContainsExactly(
            "Ready: 12 timber-framed wall",
            "CanBeMade: 20 timber-framed wall: a builder will make them",
            "Blocked: 8 timber-framed wall: needs 2 clay. No job brings clay, so put some in a chest");
    }

    [TestCase]
    public void WaitsForWhatAVillagerWillBring()
    {
        PlaceBench();
        _town.AddWorker(Jobs.Builder);
        AssertThat(Describe("planks", 4)).ContainsExactly("Blocked: 4 planks: needs 1 log. Give somebody the job of woodcutter, or put some in a chest");
        _town.AddWorker("Woodcutter");
        AssertThat(Describe("planks", 4)).ContainsExactly("Waiting: 4 planks: needs 1 log. Waiting for a woodcutter");
    }

    [TestCase]
    public void FiberComesWithTheLogs()
    {
        PlaceBench();
        _town.AddWorker(Jobs.Builder);
        _town.Give("planks", 4);
        AssertThat(Describe("bed", 1)).ContainsExactly("Blocked: 1 bed: needs 8 fiber. Give somebody the job of woodcutter, or put some in a chest");
        _town.AddWorker("Woodcutter");
        AssertThat(Describe("bed", 1)).ContainsExactly("Waiting: 1 bed: needs 8 fiber. Waiting for a woodcutter");
        _town.Give("log", 40);
        AssertThat(Describe("bed", 1)).ContainsExactly("Blocked: 1 bed: needs 8 fiber. It comes with logs. Raise the stock goal of logs, or put some in a chest");
    }

    [TestCase]
    public void SaysWhatThePlayerHasToDo()
    {
        AssertThat(Describe("door", 1)).ContainsExactly("Blocked: 1 wooden door: no carpentry bench");
        PlaceBench();
        AssertThat(Describe("door", 1)).ContainsExactly("Blocked: 1 wooden door: nobody makes it. Give somebody the job of builder or carpenter");
        _town.AddWorker("Carpenter");
        _town.Give("planks", 6);
        AssertThat(Describe("door", 1)).ContainsExactly("CanBeMade: 1 wooden door: a carpenter will make it");
    }

    [TestCase]
    public void PlanksForTheWallsDoNotBecomeADoor()
    {
        PlaceBench();
        _town.AddWorker(Jobs.Builder);
        _town.Give("planks", 10);
        IEnumerable<BlockType> blocks = Enumerable.Repeat(BlockRegistry.GetByKey("planks"), 8).Append(BlockRegistry.GetByKey("door"));
        AssertThat(_town.Town.Supplies.List(blocks).Select(supply => (supply.Item.Id.ToString(), supply.State)))
            .ContainsExactly(("planks", SiteSupplyState.Ready), ("door", SiteSupplyState.Blocked));
    }

    [TestCase]
    public void ASiteStopsOnlyWhenNothingCanGoOn()
    {
        PlaceBench();
        ConstructionSite site = PlanWall(8);
        AssertThat(_town.Town.Supplies.ExplainStop(site)).IsEqual("nobody builds. Give somebody the job of builder");
        _town.AddWorker(Jobs.Builder);
        AssertThat(_town.Town.Supplies.ExplainStop(site)).IsEqual("8 timber-framed wall: needs 2 log. Give somebody the job of woodcutter, or put some in a chest");
        _town.Give("log", 1);
        _town.Give("clay", 1);
        AssertThat(_town.Town.Supplies.ExplainStop(site)).IsNull();
    }

    private void PlaceBench() => _town.Blocks.Set(new Vector3I(-4, 1, 0), "carpentry_bench");

    private List<string> Describe(string blockKey, int count) => _town.Town.Supplies
        .List(Enumerable.Repeat(BlockRegistry.GetByKey(blockKey), count))
        .Select(supply => $"{supply.State}: {supply.Describe()}")
        .ToList();

    private ConstructionSite PlanWall(int length)
    {
        Dictionary<Vector3I, BlockType> wall = Enumerable.Range(0, length).ToDictionary(x => new Vector3I(x, 0, 0), _ => BlockRegistry.GetByKey("timber_wall"));
        ConstructionSite site = new(new Vector3I(6, 1, 4), new BuildingDesign("Wall", "timber_wall", new Vector3I(length, 1, 1), Depth: 0, wall));
        _town.Town.Sites.Add(site);
        return site;
    }
}
