using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class RecruiterTest
{
    private static readonly Vector3I Bed = new(1, 1, 1);
    private static readonly Vector3I TradeCounter = new(10, 1, 1);
    private static readonly Traits AllTraits = Traits.Load();
    private static readonly Outfit Clothes = new("red_hoodie", "red_hoodie", "red_hoodie");
    private static readonly Person Ada = new("Ada", "ordinary", Clothes);
    private static readonly Person Bruno = new("Bruno", "strong", Clothes);

    private BlockSketch _blocks = null!;
    private Villagers _villagers = null!;
    private Recruiter _recruiter = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _blocks = new BlockSketch();
        Fixtures fixtures = new(WorldEdits.None, _blocks.GetBlock);
        BuildingInspector buildings = new(BuildingInspector.LoadTypes(), fixtures, _blocks);
        _blocks.BlockChanged += fixtures.OnBlockChanged;
        _blocks.BlockChanged += buildings.OnBlockChanged;
        WalkGrid grid = WalkGrid.Over(_blocks);
        Wardrobe wardrobe = new();
        _villagers = new Villagers { VillagerScene = GD.Load<PackedScene>("res://villagers/villager.tscn") };
        _villagers.Setup(grid, _ => true, wardrobe, AllTraits, TestContent.Items);
        _recruiter = new Recruiter(AllTraits, buildings, _villagers, grid);

        _blocks.Fill(new Vector3I(-5, 0, -5), new Vector3I(15, 0, 15), "planks");
        _blocks.Set(TradeCounter, "trade_counter");
    }

    [AfterTest]
    public void AfterTest() => _villagers.Free();

    [TestCase]
    public void NobodyComesWithoutAHome()
    {
        AssertThat(_recruiter.Welcome([Ada], TradeCounter)).IsFalse();
        AssertThat(_villagers.Count).IsEqual(0);
    }

    [TestCase]
    public void WhoIsWelcomeArrivesAtTheTradeSpotAndGetsTheBed()
    {
        _blocks.BuildHome(Bed);
        AssertThat(_recruiter.Welcome([Ada], TradeCounter)).IsTrue();
        Villager villager = _villagers.All.Single();
        AssertThat(villager.Person).IsEqual(Ada);
        AssertThat(villager.Bed!.Value).IsEqual(Bed);
        AssertThat((villager.Cell - TradeCounter).LengthSquared()).IsLessEqual(2);
        AssertThat(_recruiter.Welcome([Bruno], TradeCounter)).AppendFailureMessage("one person per bed").IsFalse();
    }

    [TestCase]
    public void ThePlayersBedIsNotFree()
    {
        _blocks.BuildHome(Bed);
        AssertThat(_recruiter.KeepForPlayer(Bed)).IsTrue();
        AssertThat(_recruiter.Welcome([Ada], TradeCounter)).IsFalse();
        _recruiter.PlayerBed = null;
        AssertThat(_recruiter.Welcome([Ada], TradeCounter)).IsTrue();
    }

    [TestCase]
    public void AVillagerLeavesTheirBedToThePlayerIfThereIsAnother()
    {
        Vector3I otherBed = Bed + 6 * Vector3I.Back;
        _blocks.BuildHome(Bed);
        _recruiter.Welcome([Ada], TradeCounter);
        AssertThat(_recruiter.KeepForPlayer(Bed)).IsFalse();
        AssertThat(_recruiter.PlayerBed == null).IsTrue();

        _blocks.BuildHome(otherBed);
        AssertThat(_recruiter.KeepForPlayer(Bed)).IsTrue();
        AssertThat(_recruiter.PlayerBed == Bed).IsTrue();
        AssertThat(_villagers.All.Single().Bed == otherBed).IsTrue();
    }

    [TestCase]
    public void TwoVillagersSwapTheirBeds()
    {
        Vector3I otherBed = Bed + 6 * Vector3I.Back;
        _blocks.BuildHome(Bed);
        _blocks.BuildHome(otherBed);
        _recruiter.Welcome([Ada, Bruno], TradeCounter);
        Villager ada = _recruiter.FindOwner(Bed)!;
        Villager bruno = _recruiter.FindOwner(otherBed)!;
        _recruiter.Give(Bed, bruno);
        AssertThat(bruno.Bed == Bed && ada.Bed == otherBed).IsTrue();

        _recruiter.PlayerBed = null;
        _villagers.Remove(ada);
        _recruiter.KeepForPlayer(otherBed);
        _recruiter.Give(otherBed, bruno);
        AssertThat(bruno.Bed == otherBed && _recruiter.PlayerBed == Bed).IsTrue();
    }

    [TestCase]
    public void ABedThatIsGoneIsNoLongerThePlayers()
    {
        _blocks.BuildHome(Bed);
        _recruiter.KeepForPlayer(Bed);
        _blocks.RemoveBlock(Bed);
        _recruiter.Tick(10.0);
        AssertThat(_recruiter.PlayerBed == null).IsTrue();
    }

    [TestCase]
    public void WhoHasNoBedGetsTheNextFreeOne()
    {
        _villagers.Add(new Vector3I(8, 1, 8));
        _recruiter.Tick(10.0);
        AssertThat(_villagers.All[0].Bed.HasValue).IsFalse();
        _blocks.BuildHome(Bed);
        _recruiter.Tick(10.0);
        AssertThat(_villagers.All[0].Bed).IsEqual(Bed);
        _blocks.RemoveBlock(Bed);
        _recruiter.Tick(10.0);
        AssertThat(_villagers.All[0].Bed.HasValue).IsFalse();
    }

    [TestCase]
    public void AGroupComesTogetherOrNotAtAll()
    {
        _blocks.BuildHome(Bed);
        Person[] group = [Ada, Bruno];
        AssertThat(_recruiter.Welcome(group, TradeCounter)).IsFalse();
        AssertThat(_villagers.Count).IsEqual(0);
        _blocks.BuildHome(Bed + new Vector3I(0, 0, 6));
        AssertThat(_recruiter.Welcome(group, TradeCounter)).IsTrue();
        AssertThat(_villagers.All.Select(villager => villager.Bed).Distinct().Count()).IsEqual(2);
    }
}
