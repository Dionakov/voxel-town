using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class SiteAimTest
{
    private static readonly Vector3 Eyes = new(8.5f, 1.5f, 0.5f);

    private TestTown _town = null!;
    private SiteAim _aim = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _town = new TestTown();
        _aim = new SiteAim(_town.Blocks, _town.Towns);
        Dictionary<Vector3I, BlockType> wall = Enumerable.Range(0, 4).ToDictionary(x => new Vector3I(x, 0, 0), _ => BlockRegistry.GetByKey("planks"));
        _town.Town.Sites.Add(new ConstructionSite(new Vector3I(8, 1, 6), new BuildingDesign("Wall", "planks", new Vector3I(4, 1, 1), Depth: 0, wall)));
        _town.AddWorker(Jobs.Builder);
        _town.Blocks.Set(new Vector3I(9, 1, 6), "planks");
    }

    [AfterTest]
    public void AfterTest() => _town.Free();

    [TestCase]
    public void SaysHowFarTheSiteIsAndWhatItWaitsFor()
    {
        AimHint hint = _aim.Describe(Eyes, Vector3.Back)!;
        AssertThat(hint.Name).IsEqual("Wall");
        AssertThat(hint.Detail).IsEqual("1 of 4 blocks");
        AssertThat(hint.Problem).IsEqual("Waits for you:\n3 planks: no carpentry bench");
        _town.Give("planks", 3);
        AssertThat(_aim.Describe(Eyes, Vector3.Back)!.Problem).IsEqual("");
    }

    [TestCase]
    public void SeesNoSiteBehindAWallOrInAnotherDirection()
    {
        AssertThat(_aim.Describe(Eyes, Vector3.Forward)).IsNull();
        _town.Blocks.Set(new Vector3I(8, 1, 3), "stone");
        AssertThat(_aim.Describe(Eyes, Vector3.Back)).IsNull();
    }
}
