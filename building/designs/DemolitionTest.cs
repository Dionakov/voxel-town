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
        Vector3I chest = Bed + Vector3I.Back;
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
        BuildingDesign home = new DesignCopier(_town.Blocks, TestContent.Items).CopyBox("Home", "bed", new BlockBox(Bed - Vector3I.One, Bed + 3 * Vector3I.One)).Design;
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

    private ConstructionSite PlanDemolition() =>
        new Demolition(_town.Blocks, TestContent.Items).Plan(_town.Town.Buildings.FindAround(Bed)!);
}
