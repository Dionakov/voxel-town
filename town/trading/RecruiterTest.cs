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

    private BlockSketch _blocks = null!;
    private Villagers _villagers = null!;
    private Purse _purse = null!;
    private Trade _trade = null!;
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
        VillagerSkins skins = VillagerSkins.Load();
        _villagers = new Villagers { VillagerScene = GD.Load<PackedScene>("res://villagers/villager.tscn") };
        _villagers.Setup(grid, _ => true, skins, AllTraits, TestContent.Items);
        _purse = new Purse();
        _trade = new Trade(new PriceBook(), new PeopleMaker(AllTraits, skins, new SeededRandom(1)), _purse);
        _trade.FillForHire([]);
        _recruiter = new Recruiter(_trade, AllTraits, buildings, _villagers, grid);

        _blocks.Fill(new Vector3I(-5, 0, -5), new Vector3I(15, 0, 15), "planks");
        _blocks.Set(TradeCounter, "trade_counter");
        _purse.Earn(5000);
    }

    [AfterTest]
    public void AfterTest() => _villagers.Free();

    [TestCase]
    public void NobodyComesWithoutAHome()
    {
        AssertThat(_recruiter.Hire(0, TradeCounter)).IsFalse();
        AssertThat(_purse.Toxels).IsEqual(5000);
    }

    [TestCase]
    public void SaysWhySomebodyCannotBeHired()
    {
        Person person = _trade.ForHire[0];
        AssertThat(_recruiter.ExplainRefusal(person)).IsEqual("Needs a free bed");
        _blocks.BuildHome(Bed);
        AssertThat(_recruiter.ExplainRefusal(person)).IsNull();
        _purse.Pay(5000);
        AssertThat(_recruiter.ExplainRefusal(person)).IsEqual("Not enough Toxels");
    }

    [TestCase]
    public void WhoIsHiredArrivesAtTheTradeSpotAndGetsTheBed()
    {
        _blocks.BuildHome(Bed);
        Person person = _trade.ForHire[0];
        AssertThat(_recruiter.Hire(0, TradeCounter)).IsTrue();
        Villager villager = _villagers.All.Single();
        AssertThat(villager.Person).IsEqual(person);
        AssertThat(villager.Bed!.Value).IsEqual(Bed);
        AssertThat((villager.Cell - TradeCounter).LengthSquared()).IsLessEqual(2);
        AssertThat(_recruiter.Hire(0, TradeCounter)).AppendFailureMessage("one person per bed").IsFalse();
    }

    [TestCase]
    public void ThePlayersBedIsNotFree()
    {
        _blocks.BuildHome(Bed);
        AssertThat(_recruiter.KeepForPlayer(Bed)).IsTrue();
        AssertThat(_recruiter.ExplainRefusal(_trade.ForHire[0])).IsEqual("Needs a free bed");
        _recruiter.PlayerBed = null;
        AssertThat(_recruiter.Hire(0, TradeCounter)).IsTrue();
    }

    [TestCase]
    public void AVillagerLeavesTheirBedToThePlayerIfThereIsAnother()
    {
        Vector3I otherBed = Bed + 6 * Vector3I.Back;
        _blocks.BuildHome(Bed);
        _recruiter.Hire(0, TradeCounter);
        AssertThat(_recruiter.KeepForPlayer(Bed)).IsFalse();
        AssertThat(_recruiter.PlayerBed == null).IsTrue();

        _blocks.BuildHome(otherBed);
        AssertThat(_recruiter.KeepForPlayer(Bed)).IsTrue();
        AssertThat(_recruiter.PlayerBed == Bed).IsTrue();
        AssertThat(_villagers.All.Single().Bed == otherBed).IsTrue();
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
    public void TheFirstVillagerIsCheapUnlessTheyHaveATalent()
    {
        AssertThat(_trade.ForHire.Select(_recruiter.GetPrice)).ContainsExactly(500, 500, 2500);
        _blocks.BuildHome(Bed);
        _recruiter.Hire(0, TradeCounter);
        AssertThat(_purse.Toxels).IsEqual(4500);
        AssertThat(_trade.ForHire.Select(_recruiter.GetPrice)).ContainsExactly(1000, 750, 2500);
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
        Person[] group = _trade.ForHire.Take(2).ToArray();
        AssertThat(_recruiter.Welcome(group, TradeCounter)).IsFalse();
        AssertThat(_villagers.Count).IsEqual(0);
        _blocks.BuildHome(Bed + new Vector3I(0, 0, 6));
        AssertThat(_recruiter.Welcome(group, TradeCounter)).IsTrue();
        AssertThat(_villagers.All.Select(villager => villager.Bed).Distinct().Count()).IsEqual(2);
        AssertThat(_purse.Toxels).IsEqual(5000);
    }
}
