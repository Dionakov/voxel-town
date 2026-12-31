using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class FarPlacesTest
{
    private TestTown _town = null!;
    private Settlers _settlers = null!;
    private FarPlaces _farPlaces = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _town = new TestTown();
        _settlers = new Settlers(
            Settlers.Load(),
            TestTown.CreateVillagers(_town.Blocks),
            _town.Town,
            WalkGrid.Over(_town.Blocks),
            _ => [],
            TestContent.Items,
            new Wardrobe(),
            new SeededRandom(1));
        Landmark tower = GD.Load<Landmark>("res://world/generation/landmarks/data/watchtower.tres");
        _farPlaces = new FarPlaces(_settlers, _town.Town, _ => Enumerable.Range(1, 20).Select(index => new LandmarkPlan(tower, new Vector3I(100 * index, 1, 0))));
    }

    [AfterTest]
    public void AfterTest()
    {
        _settlers.Met.Free();
        _town.Free();
    }

    [TestCase]
    public void TheMapShowsTheSettlersThatThePlayerHasMet()
    {
        AssertThat(_farPlaces.List(Vector3I.Zero).Count).IsEqual(0);
        Add(_settlers.Met, "Maud", "teacher");
        AssertThat(_farPlaces.List(Vector3I.Zero).Single().Name).IsEqual("Maud");
    }

    [TestCase]
    public void AScoutInTheTownShowsTheNearestRuins()
    {
        Add(_town.Villagers, "Iris", "scout");
        AssertThat(_farPlaces.List(Vector3I.Zero).Count).IsEqual(FarPlaces.RuinCount);
        AssertThat(_farPlaces.List(Vector3I.Zero)[0]).IsEqual(new Place("Watchtower", new Vector3I(100, 1, 0)));
    }

    private static void Add(Villagers villagers, string name, string traitId)
    {
        Vector3I cell = new(3, 1, 3);
        villagers.Add(new VillagerState(cell, StrollCenter: cell, Person: new Person(name, traitId, new Outfit("red_hoodie", "red_hoodie", "red_hoodie")), WalkedDistanceTotal: 0.0));
    }
}
