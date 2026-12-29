using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class DemolitionTest
{
    private static readonly Vector3I Bed = new(10, 1, 10);

    private TestTown _town = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _town = new TestTown();
        _town.Blocks.BuildHome(Bed);
    }

    [AfterTest]
    public void AfterTest() => _town.Free();

    [TestCase]
    public void BuildersTakeAHomeDownAndKeepItsBlocks()
    {
        Vector3I chest = Bed + 2 * Vector3I.Back;
        _town.Blocks.Set(chest, Chests.BlockKey);
        ConstructionSite site = PlanDemolition();
        AssertThat(site.IsDemolition).IsTrue();
        _town.Town.Sites.Add(site);
        _town.AddWorker(Jobs.Builder);
        _town.TickUntil(() => _town.Town.Sites.All.Count == 0, maxSeconds: 900.0);
        AssertThat(_town.Town.Sites.All.Count).IsEqual(0);
        AssertThat(_town.Blocks.GetKey(Bed)).IsEqual("air");
        AssertThat(_town.Blocks.GetKey(Bed + Vector3I.Down)).IsEqual("grass");
        AssertThat(_town.Blocks.GetKey(chest)).IsEqual(Chests.BlockKey);
        _town.TickFor(seconds: 30.0);
        AssertThat(_town.CountStock("bed")).IsEqual(1);
    }

    [TestCase]
    public void AHomeThatMovesKeepsItsVillager()
    {
        Vector3I newOrigin = new(-12, 0, 8);
        BuildingDesign home = new DesignCopier(_town.Blocks, TestContent.Items).CopyRoom(_town.Town.Buildings.FindAround(Bed)!).Design;
        _town.Town.Sites.Add(new ConstructionSite(newOrigin, home, PlanDemolition()));
        Villager owner = _town.AddWorker(Jobs.Builder, Bed);
        foreach (string itemId in new[] { "bed", "table", "chair", "door" })
        {
            _town.Give(itemId, 1);
        }
        _town.Give("planks", 100);
        _town.TickUntil(() => _town.Town.Sites.All[0].IsDemolition, maxSeconds: 900.0);
        AssertThat(owner.Bed == newOrigin + Vector3I.One).IsTrue();
        AssertThat(_town.Town.Buildings.ListValid("bed").Count()).IsEqual(2);
        _town.TickUntil(() => _town.Town.Sites.All.Count == 0, maxSeconds: 900.0);
        AssertThat(_town.Town.Buildings.ListValid("bed").Count()).IsEqual(1);
    }

    [TestCase]
    public void AnLShapedHomeMovesWithItsRoofAndPorch()
    {
        // Add a wing, a stepped roof and a porch, so that the building covers its lowest corner.
        Vector3I corner = Bed - Vector3I.One;
        _town.Blocks.Fill(corner + new Vector3I(4, 0, 2), corner + new Vector3I(8, 4, 4), "planks");
        _town.Blocks.Fill(corner + new Vector3I(4, 1, 3), corner + new Vector3I(7, 3, 3), "air");
        Vector3I ridge = corner + new Vector3I(2, 6, 2);
        _town.Blocks.Fill(corner + new Vector3I(1, 5, 0), corner + new Vector3I(3, 5, 4), "planks");
        _town.Blocks.Set(ridge, "planks");
        Vector3I post = corner + new Vector3I(7, 1, 0);
        _town.Blocks.Fill(corner + new Vector3I(5, 4, 0), corner + new Vector3I(7, 4, 1), "planks");
        _town.Blocks.Fill(post, post + 2 * Vector3I.Up, "planks");

        Building home = _town.Town.Buildings.FindAround(Bed)!;
        IReadOnlySet<Vector3I> cells = new BuildingBlocks(_town.Blocks).FindConnected(home, []);
        BuildingDesign design = new DesignCopier(_town.Blocks, TestContent.Items).CopyBlocks("Home", home, cells).Design;
        Vector3I newOrigin = new(-16, 0, 8);
        ConstructionSite site = new(newOrigin, design, new Demolition(_town.Blocks, TestContent.Items).Plan(home, cells, []));
        AssertThat(_town.Town.Sites.ExplainProblem(site)).IsNull();
        _town.Town.Sites.Add(site);
        _town.AddWorker(Jobs.Builder);
        _town.AddWorker(Jobs.Builder);
        foreach (string itemId in new[] { "bed", "table", "chair", "door" })
        {
            _town.Give(itemId, 1);
        }
        _town.Give("planks", 250);
        _town.TickUntil(() => _town.Town.Sites.All.Count == 0, maxSeconds: 1800.0);
        AssertThat(_town.Town.Sites.All.Count).IsEqual(0);
        AssertThat(_town.Blocks.GetKey(newOrigin + ridge - corner)).IsEqual("planks");
        AssertThat(_town.Blocks.GetKey(newOrigin + post - corner)).IsEqual("planks");
        AssertThat(_town.Town.Buildings.ListValid("bed")).ContainsExactly(newOrigin + Vector3I.One);
        AssertThat(_town.Blocks.GetKey(ridge)).IsEqual("air");
        AssertThat(_town.Blocks.GetKey(post)).IsEqual("air");
    }

    [TestCase]
    public void AWallSharedWithTheHomeNextDoorStays()
    {
        _town.Blocks.BuildHome(Bed + 4 * Vector3I.Right);
        ConstructionSite site = PlanDemolition();
        AssertThat(site.Find(Bed + new Vector3I(3, 1, 1)) == null).IsTrue();
        AssertThat(site.Find(Bed + new Vector3I(-1, 1, 1))!.Id == BlockId.Air).IsTrue();
    }

    private ConstructionSite PlanDemolition()
    {
        Building home = _town.Town.Buildings.FindAround(Bed)!;
        return new Demolition(_town.Blocks, TestContent.Items).Plan(home, new BuildingBlocks(_town.Blocks).FindRoom(home), _town.Town.Buildings.ListNeighbors(home));
    }
}
