using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class TradeRoutesTest
{
    private static readonly Vector3I Start = new(0, 1, 0);
    private static readonly Vector3I End = new(300, 1, 0);
    private const double SecondsWithoutRoad = 300.0 / WalkerSpeeds.DefaultWalk;

    private BlockSketch _blocks = null!;
    private Fixtures _fixtures = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _blocks = new BlockSketch();
        _fixtures = new Fixtures(WorldEdits.None, _blocks.GetBlock);
        _blocks.BlockChanged += _fixtures.OnBlockChanged;
    }

    [TestCase]
    public void WithoutARoadTheyGoStraight()
    {
        TradeRoute route = Find();
        AssertThat(route.Seconds).IsEqualApprox(SecondsWithoutRoad, 0.1);
        AssertThat(route.FindOnRoad(20.0) == null).IsTrue();
    }

    [TestCase]
    public void ARoadAllTheWayMakesTheTripFaster()
    {
        Pave(5, 295);
        TradeRoute route = Find();
        AssertThat(route.Seconds).IsBetween(SecondsWithoutRoad / 1.5, SecondsWithoutRoad / 1.5 + 5.0);
        Vector3 middle = route.FindOnRoad(route.Seconds / 2.0)!.Value;
        AssertThat(middle.X).IsBetween(145.0f, 155.0f);
        AssertThat(middle.Y).IsEqual(1.0f);
        AssertThat(middle.Z).IsEqual(1.0f);
    }

    [TestCase]
    public void HalfARoadHelpsHalf()
    {
        Pave(5, 150);
        AssertThat(Find().Seconds).IsBetween(SecondsWithoutRoad * 0.8, SecondsWithoutRoad * 0.88);
    }

    [TestCase]
    public void ABridgeDoesNotEndTheRoad()
    {
        Pave(5, 140);
        Pave(150, 295);
        AssertThat(Find().Seconds).IsLess(SecondsWithoutRoad / 1.5 + 8.0);
    }

    [TestCase]
    public void ARoadToSomewhereElseIsLeftAside()
    {
        _blocks.Fill(new Vector3I(0, 0, 5), new Vector3I(1, 0, 200), RoadKind.Paved.BlockKey);
        AssertThat(Find().Parts.Count(part => part.IsOnRoad)).IsEqual(0);
    }

    private TradeRoute Find() => new TradeRoutes(_fixtures).Find(Start, End);

    private void Pave(int fromX, int toX) => _blocks.Fill(new Vector3I(fromX, 0, 0), new Vector3I(toX, 0, 1), RoadKind.Paved.BlockKey);
}
