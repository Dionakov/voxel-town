using System.Collections.Generic;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class SiteWatchTest
{
    private readonly List<string> _said = [];
    private TestTown _town = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _said.Clear();
        _town = new TestTown();
        _town.Town.SiteWatch.Stopped += (name, reason) => _said.Add($"{name}: {reason}");
        _town.AddWorker(Jobs.Builder);
    }

    [AfterTest]
    public void AfterTest() => _town.Free();

    [TestCase]
    public void SaysOnceThatASiteStopped()
    {
        Plan("planks", new Vector3I(6, 1, 4));
        Watch();
        Watch();
        AssertThat(_said).ContainsExactly("planks: 1 planks: no carpentry bench");
    }

    [TestCase]
    public void SaysItAgainAfterTheSiteWentOn()
    {
        Plan("planks", new Vector3I(6, 1, 4));
        Watch();
        _town.Give("planks", 1);
        Watch();
        AssertThat(_said.Count).IsEqual(1);
        _town.Town.Chests.Find(TestTown.ChestCell)!.Take(TestContent.Items.Get("planks"), 1);
        Watch();
        AssertThat(_said.Count).IsEqual(2);
    }

    [TestCase]
    public void TheManyPartsOfARoadCountAsOne()
    {
        Plan("paving", new Vector3I(6, 0, 4));
        Plan("paving", new Vector3I(7, 0, 4));
        Watch();
        AssertThat(_said.Count).IsEqual(1);
    }

    private void Watch() => _town.Town.SiteWatch.Tick(delta: 10.0);

    private void Plan(string blockKey, Vector3I position)
    {
        Dictionary<Vector3I, BlockType> blocks = new() { [Vector3I.Zero] = BlockRegistry.GetByKey(blockKey) };
        _town.Town.Sites.Add(new ConstructionSite(position, new BuildingDesign(blockKey, blockKey, Vector3I.One, Depth: 0, blocks)));
    }
}
