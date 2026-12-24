using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class FootfallTest
{
    private static readonly Vector3I Path = new(3, 1, 0);
    private static readonly Vector3I Meadow = new(9, 1, 9);

    private Footfall _footfall = null!;

    [BeforeTest]
    public void BeforeTest() => _footfall = new Footfall();

    [TestCase]
    public void ThePlaceWithTheMostStepsComesFirst()
    {
        _footfall.Add(Meadow);
        _footfall.Add(Path);
        _footfall.Add(Path);
        AssertThat(_footfall.ListBusiest(maxCells: 1).Single().Cell == Path).IsTrue();
        AssertThat(_footfall.GetCount(Path)).IsEqual(2.0);
    }

    [TestCase]
    public void OldStepsFadeAndAreForgotten()
    {
        _footfall.Add(Meadow);
        _footfall.Tick(Footfall.FadingSeconds);
        _footfall.Add(Path);
        AssertThat(_footfall.ListBusiest(maxCells: 10).Count).IsEqual(1);
        AssertThat(_footfall.GetCount(Meadow)).IsEqual(0.0);
    }

    [TestCase]
    public void OnlyWorkCounts()
    {
        TestTown town = new();
        town.AddWorker(Jobs.None);
        town.TickFor(seconds: 40.0);
        AssertThat(town.Villagers.Footfall.ListBusiest(maxCells: 10).Count).IsEqual(0);
        town.Blocks.Set(new Vector3I(12, 1, 0), "carpentry_bench");
        town.Give("log", 4);
        town.AddWorker("Carpenter");
        town.TickFor(seconds: 40.0);
        AssertThat(town.Villagers.Footfall.ListBusiest(maxCells: 10).Count).IsGreater(5);
        town.Free();
    }
}
