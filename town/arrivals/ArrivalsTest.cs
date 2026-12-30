using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class ArrivalsTest
{
    private static readonly Vector3I TradeCounter = new(-10, 1, -15);

    private TestTown _town = null!;
    private Arrivals _arrivals = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _town = new TestTown();
        _arrivals = _town.Town.Arrivals;
        // The Trade Spot is built like a home, with the counter in place of the bed.
        _town.Blocks.BuildHome(TradeCounter, "trade_counter");
        AddVillagers(Arrivals.MinVillagersForGroups);
        _town.Give("bread", 100);
        BuildHomes(3);
    }

    [AfterTest]
    public void AfterTest() => _town.Free();

    [TestCase]
    public void AGroupAsForManyAsTheFreeBedsWaitsForAnAnswer()
    {
        WaitForGroup();
        AssertThat(_arrivals.Group).HasSize(3);
        AssertThat(_town.Villagers.Count).AppendFailureMessage("nobody comes unasked").IsEqual(Arrivals.MinVillagersForGroups);
        AssertThat(_arrivals.Welcome(TradeCounter)).IsTrue();
        AssertThat(_town.Villagers.Count).IsEqual(Arrivals.MinVillagersForGroups + 3);
        AssertThat(_arrivals.Group).IsEmpty();
    }

    [TestCase(Arrivals.MinVillagersForGroups, 4)]
    [TestCase(30, 6)]
    [TestCase(80, 12)]
    public void ALargerTownDrawsLargerGroups(int villagers, int expectedSize)
    {
        BuildHomes(16);
        _town.Give("bread", 400);
        AddVillagers(villagers - _town.Villagers.Count);
        WaitForGroup();
        AssertThat(_arrivals.Group).HasSize(expectedSize);
        AssertThat(_arrivals.Group.Select(person => person.Name).Distinct().Count()).IsEqual(expectedSize);
    }

    [TestCase]
    public void WhoIsSentAwayLeavesRoomForAnotherGroupLater()
    {
        WaitForGroup();
        _arrivals.SendAway();
        _arrivals.Tick(1.0);
        AssertThat(_arrivals.Group).IsEmpty();
        WaitForGroup();
        AssertThat(_arrivals.Group).IsNotEmpty();
    }

    [TestCase]
    public void NobodyComesToATownWithoutEnoughFood()
    {
        _town.Town.Chests.Find(TestTown.ChestCell)!.Take(TestContent.Items.Get("bread"), 80);
        WaitForGroup();
        AssertThat(_arrivals.Group).IsEmpty();
    }

    [TestCase]
    public void AGroupWaitsWhenItsBedsAreGone()
    {
        WaitForGroup();
        _town.Blocks.RemoveBlock(GetBed(0));
        AssertThat(_arrivals.Welcome(TradeCounter)).IsFalse();
        AssertThat(_arrivals.Group).HasSize(3);
    }

    [TestCase]
    public void ASaveKeepsWhoWaits()
    {
        WaitForGroup();
        ArrivalsState state = TestSave.Reload(_arrivals.GetState());
        AssertThat(SaveJson.Write(state)).IsEqual(SaveJson.Write(_arrivals.GetState()));
    }

    [TestCase]
    public void PeopleComeOneAtATimeToANewTown()
    {
        StartNewTown();
        AssertThat(_arrivals.Describe()).IsEqual("Somebody comes in about 1 min");
        _arrivals.Tick(Arrivals.SecondsToPrepare + 1.0);
        AssertThat(_arrivals.Group).HasSize(1);
        AssertThat(_arrivals.Welcome(TradeCounter)).IsTrue();
        AssertThat(_arrivals.Describe()).IsEqual("Somebody comes in about 5 min");
        _arrivals.Tick(Arrivals.SecondsBetweenPeople - 1.0);
        AssertThat(_arrivals.Group).IsEmpty();
        _arrivals.Tick(2.0);
        AssertThat(_arrivals.Group).HasSize(1);
    }

    [TestCase]
    public void SaysWhyNobodyComes()
    {
        StartNewTown();
        _town.Town.Chests.Find(TestTown.ChestCell)!.Take(TestContent.Items.Get("bread"), 98);
        AssertThat(_arrivals.Describe()).IsEqual("Nobody comes: the chests hold 2 meals, and it takes 3");
        for (int index = 0; index < 3; index++)
        {
            _town.Blocks.RemoveBlock(GetBed(index));
        }
        AssertThat(_arrivals.Describe()).IsEqual("Nobody comes: no free bed in a home");
        _town.Blocks.RemoveBlock(TradeCounter);
        AssertThat(_arrivals.Describe()).IsEqual("Nobody comes: the town has no Trade Spot");
    }

    [TestCase]
    public void NobodyComesRightAfterTheTownGotReady()
    {
        StartNewTown();
        _town.Blocks.RemoveBlock(TradeCounter);
        _arrivals.Tick(Arrivals.SecondsBetweenPeople);
        _town.Blocks.BuildHome(TradeCounter, "trade_counter");
        _arrivals.Tick(Arrivals.SecondsToPrepare - 1.0);
        AssertThat(_arrivals.Group).IsEmpty();
        _arrivals.Tick(2.0);
        AssertThat(_arrivals.Group).HasSize(1);
    }

    /// <summary>Starts again with the same buildings and food, but without villagers.</summary>
    private void StartNewTown()
    {
        _town.Free();
        _town = new TestTown();
        _arrivals = _town.Town.Arrivals;
        _town.Blocks.BuildHome(TradeCounter, "trade_counter");
        _town.Give("bread", 100);
        BuildHomes(3);
    }

    private void AddVillagers(int count)
    {
        for (int index = 0; index < count; index++)
        {
            _town.AddWorker(Jobs.None);
        }
    }

    private void WaitForGroup() => _arrivals.Tick(Arrivals.SecondsBetweenGroups + 1.0);

    private void BuildHomes(int count)
    {
        for (int index = 0; index < count; index++)
        {
            _town.Blocks.BuildHome(GetBed(index));
        }
    }

    private static Vector3I GetBed(int index) => new(-20 + 6 * index, 1, 12);
}
