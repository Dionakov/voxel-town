using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class ShipmentsTest
{
    private static readonly ItemDefinition Bread = TestContent.Items.Get("bread");
    private static readonly Vector3I Flag = new(300, 1, 0);
    private const double TripSeconds = 320.0 / WalkerSpeeds.DefaultWalk;
    private static readonly Vector3I Counter = new(10, 1, 10);
    private static readonly Vector3I FarChest = Flag + new Vector3I(5, 0, 0);
    private static readonly Vector3I FarCounter = Flag + new Vector3I(5, 0, 10);

    private TestTown _town = null!;
    private Town _newTown = null!;

    private Shipments Shipments => _town.Towns.Shipments;

    /// <summary>Two towns, each with a chest and a Trade Spot.</summary>
    [BeforeTest]
    public void BeforeTest()
    {
        _town = new TestTown();
        _town.Blocks.Set(FarChest, Chests.BlockKey);
        BuildTradeSpot(_town, Counter);
        BuildTradeSpot(_town, FarCounter);
        _newTown = _town.Towns.Add(Flag);
    }

    [AfterTest]
    public void AfterTest() => _town.Free();

    [TestCase]
    public void ACarrierBringsWhatATownOrdered()
    {
        GiveSpare(100);
        Worker carrier = _town.AddWorker(Jobs.Carrier).Worker;
        _newTown.Orders.Set(Bread, 100);
        _town.TickUntil(() => carrier.IsAway, 30.0);
        AssertThat(Shipments.CountUnderway(_newTown, Bread)).IsEqual(carrier.Load.Capacity);
        AssertThat(_newTown.Chests.CountOf(Bread)).IsEqual(0);
        Shipments.Tick(TripSeconds);
        AssertThat(_newTown.Chests.CountOf(Bread)).IsEqual(carrier.Load.Capacity);
        AssertThat(Shipments.DeliveredCount).IsEqual(carrier.Load.Capacity);
    }

    [TestCase]
    public void CarriersComeBackToWork()
    {
        Worker carrier = SendCarrier(100).Worker;
        Shipments.Tick(TripSeconds);
        AssertThat(carrier.IsAway).IsTrue();
        Shipments.Tick(TripSeconds);
        AssertThat(carrier.IsAway).IsFalse();
        AssertThat(Shipments.All).IsEmpty();
        _town.TickUntil(() => carrier.IsAway, 30.0);
        AssertThat(carrier.IsAway).IsTrue();
    }

    [TestCase]
    public void CarriersAreSeenOnARoad()
    {
        _town.Blocks.Fill(new Vector3I(0, 0, 14), new Vector3I(25, 0, 15), RoadKind.Paved.BlockKey);
        Villager carrier = SendCarrier(100);
        _town.TickUntil(() => !carrier.Visible, 1.0);
        AssertThat(carrier.Visible).IsFalse();
        Shipments.Tick(3.0);
        _town.TickFor(0.1);
        AssertThat(carrier.Visible).IsTrue();
        AssertThat(carrier.Position.X).IsBetween(10.0f, 25.0f);
        AssertThat(carrier.Position.Y).IsEqual(1.0f);
        Shipments.Tick(20.0);
        _town.TickFor(0.1);
        AssertThat(carrier.Visible).IsFalse();
    }

    [TestCase]
    public void CarriersBringGoodsOnTheWayBackToo()
    {
        ItemDefinition coal = TestContent.Items.Get("coal");
        _newTown.Chests.Add(coal, 100);
        _town.Town.Orders.Set(coal, 5);
        SendCarrier(100);
        Shipments.Tick(TripSeconds);
        AssertThat(Shipments.CountUnderway(_town.Town, coal)).IsEqual(5);
        Shipments.Tick(TripSeconds);
        AssertThat(_town.CountStock("coal")).IsEqual(5);
    }

    [TestCase]
    public void CarriersLeaveATownThatIsFarFromThePlayer()
    {
        GiveSpare(100);
        Worker carrier = _town.AddWorker(Jobs.Carrier).Worker;
        _town.IsLoaded = false;
        _newTown.Orders.Set(Bread, 100);
        Shipments.Tick(5.0);
        AssertThat(carrier.IsAway).IsTrue();
    }

    [TestCase]
    public void ATownKeepsWhatItNeeds()
    {
        int before = _town.Town.Goals.GetGoal(Bread);
        SendCarrier(5);
        AssertThat(Shipments.CountUnderway(_newTown, Bread)).IsEqual(5);
        AssertThat(_town.CountStock("bread")).IsLess(before);
        AssertThat(_town.Town.CountSpare(Bread)).IsEqual(0);
    }

    [TestCase]
    public void TwoOrdersForTheSameGoodsDoNotGoBackAndForth()
    {
        GiveSpare(100);
        _town.Town.Orders.Set(Bread, _town.CountStock("bread"));
        AssertThat(FindReasonToStay()).IsEqual("No other town has ordered what this one can spare");
    }

    [TestCase]
    public void NobodyLeavesWithoutATradeSpotOnBothSides()
    {
        GiveSpare(100);
        _town.Blocks.RemoveBlock(FarCounter);
        AssertThat(FindReasonToStay()).IsEqual("No other town has ordered what this one can spare");
        _town.Blocks.RemoveBlock(Counter);
        AssertThat(FindReasonToStay()).IsEqual("Needs a Trade Spot to leave from");
    }

    [TestCase]
    public void CarriersWaitForRoom()
    {
        Chest chest = _newTown.Chests.Find(FarChest)!;
        chest.Add(TestContent.Items.Get("log"), Chest.Capacity - 3);
        int loaded = SendCarrier(100).Worker.Load.CountOf(Bread);
        Shipments.Tick(TripSeconds);
        AssertThat(chest.CountOf(Bread)).IsEqual(3);
        AssertThat(Shipments.CountUnderway(_newTown, Bread)).IsEqual(loaded - 3);
        chest.Take(TestContent.Items.Get("log"), 50);
        Shipments.Tick(1.0);
        AssertThat(chest.CountOf(Bread)).IsEqual(loaded);
        AssertThat(Shipments.All.Single().IsReturning).IsTrue();
    }

    [TestCase]
    public void NobodyIsMovedWhileTheyAreAway()
    {
        Villager carrier = SendCarrier(100);
        _town.Blocks.BuildHome(Flag + new Vector3I(-10, 0, 0));
        AssertThat(_newTown.Recruiter.FindFreeBed()).IsNotNull();
        AssertThat(_town.Towns.Move(carrier, _newTown)).IsFalse();
    }

    [TestCase]
    public void OrdersAndTripsComeBackFromASave()
    {
        int loaded = SendCarrier(100).Worker.Load.CountOf(Bread);
        NewTownsState saved = NewTownsState.Import(Json.ParseString(Json.Stringify(_town.Towns.GetNewTownsState().Export())).AsGodotDictionary());

        TestTown loadedTown = new();
        BuildTradeSpot(loadedTown, Counter);
        BuildTradeSpot(loadedTown, FarCounter);
        loadedTown.Villagers.Restore(_town.Villagers.GetState());
        loadedTown.Towns.Restore(saved);
        Town town = loadedTown.Towns.All[1];
        AssertThat(town.Orders.Get(Bread)).IsEqual(100);
        AssertThat(loadedTown.Towns.Shipments.CountUnderway(town, Bread)).IsEqual(loaded);
        AssertThat(loadedTown.Villagers.All.Single().Worker.IsAway).IsTrue();
        loadedTown.Free();
    }

    private Villager SendCarrier(int spare)
    {
        GiveSpare(spare);
        Villager carrier = _town.AddWorker(Jobs.Carrier);
        _newTown.Orders.Set(Bread, 100);
        _town.TickUntil(() => carrier.Worker.IsAway, 30.0);
        return carrier;
    }

    private string FindReasonToStay()
    {
        _newTown.Orders.Set(Bread, 30);
        return Shipments.FindErrand(_town.Town, _town.AddWorker(Jobs.Carrier).Worker, _town.Villagers.Work!).Reason;
    }

    /// <summary>Gives the first town this many items more than it keeps for its own goals.</summary>
    private void GiveSpare(int count)
    {
        _town.Give("bread", _town.Town.Goals.GetGoal(Bread));
        int spare = _town.Town.CountSpare(Bread);
        _town.Town.Chests.Take(Bread, spare);
        _town.Give("bread", count);
    }

    private static void BuildTradeSpot(TestTown town, Vector3I counter)
    {
        town.Blocks.BuildHome(counter);
        town.Blocks.Set(counter, "trade_counter");
    }
}
