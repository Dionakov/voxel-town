using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class WaysHomeTest
{
    private static readonly Vector3 FarAway = new(500.0f, 1.0f, 0.0f);

    private TestTown _town = null!;
    private WaysHome _ways = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _town = new TestTown();
        _ways = new WaysHome(_town.Towns);
    }

    [AfterTest]
    public void AfterTest() => _town.Free();

    [TestCase]
    public void LeadToEachTown()
    {
        Vector3I counter = new(4, 1, 0);
        _town.Blocks.Set(counter, "trade_counter");
        Vector3I flag = new(300, 1, 0);
        _town.Towns.Add(flag);
        AssertThat(_ways.List(FarAway).Select(place => place.Name)).ContainsExactly("Home town", "Second town");
        AssertThat(_ways.List(FarAway).Select(place => place.Position).SequenceEqual([counter, flag])).IsTrue();
    }

    [TestCase]
    public void LeadToTheNearestChestThatIsFarFromTheTowns()
    {
        _town.Blocks.Set(new Vector3I(4, 1, 0), "trade_counter");
        _town.Blocks.Set(new Vector3I(200, 1, 0), Chests.BlockKey);
        _town.Blocks.Set(new Vector3I(400, 1, 0), Chests.BlockKey);
        AssertThat(_ways.List(FarAway).Select(place => place.Name)).ContainsExactly("Home town", "Your chest");
        AssertThat(_ways.List(FarAway)[^1].Position.X).IsEqual(400);
        AssertThat(_ways.List(Vector3.Zero)[^1].Position.X).IsEqual(200);
    }

    [TestCase]
    public void HomeIsAroundAnyChest()
    {
        AssertThat(_ways.IsAtHome(new Vector3(20.0f, 1.0f, 0.0f))).IsTrue();
        AssertThat(_ways.IsAtHome(FarAway)).IsFalse();
    }
}
