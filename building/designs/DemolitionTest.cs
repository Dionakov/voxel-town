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

    private ConstructionSite PlanDemolition() =>
        new Demolition(_town.Blocks, TestContent.Items).Plan(_town.Town.Buildings.FindAround(Bed)!);
}
