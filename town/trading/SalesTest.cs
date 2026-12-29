using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class SalesTest
{
    private static readonly ItemDefinition Bread = TestContent.Items.Get("bread");
    private static readonly Vector3I Counter = new(10, 1, 10);

    private TestTown _town = null!;

    private Sales Sales => _town.Town.Sales;
    private Trade Trade => _town.Town.Trade;

    [BeforeTest]
    public void BeforeTest()
    {
        _town = new TestTown();
        _town.Blocks.BuildHome(Counter, "trade_counter");
    }

    [AfterTest]
    public void AfterTest() => _town.Free();

    [TestCase]
    public void AMerchantSellsWhatIsForSale()
    {
        _town.Give("bread", 200);
        _town.Give("wheat", 200);
        Sales.SetForSale(Bread, true);
        Worker merchant = _town.AddWorker(Jobs.Merchant).Worker;
        _town.TickUntil(() => Trade.Toxels > 0, 60.0);
        AssertThat(Trade.Toxels).IsGreater(0);
        AssertThat(Sales.CountEarned()).IsEqual(Trade.Toxels);
        AssertThat(_town.CountStock("bread")).IsEqual(200 - merchant.Load.Capacity);
        AssertThat(_town.CountStock("wheat")).IsEqual(200);
        AssertThat(merchant.Load.IsEmpty).IsTrue();
    }

    [TestCase]
    public void TheTownKeepsWhatItNeeds()
    {
        int kept = _town.Town.Goals.GetGoal(Bread) / 2;
        _town.Give("bread", kept + 3);
        Sales.SetForSale(Bread, true);
        Worker merchant = _town.AddWorker(Jobs.Merchant).Worker;
        _town.TickFor(120.0);
        AssertThat(_town.CountStock("bread")).IsEqual(kept);
        AssertThat(merchant.Status).IsEqual("The town can't spare what is for sale");
    }

    [TestCase]
    public void ThePlayerSellsWhatTheChestsCanSpare()
    {
        int kept = _town.Town.Goals.GetGoal(Bread) / 2;
        AssertThat(Sales.ListSpare()).IsEmpty();
        _town.Give("bread", kept + 3);
        AssertThat(Sales.ListSpare()).ContainsExactly(Bread);
        Sales.SellFromChests(Bread, 1);
        AssertThat(Sales.CountSpare(Bread)).IsEqual(2);
        Sales.SellFromChests(Bread, 100);
        AssertThat(_town.CountStock("bread")).IsEqual(kept);
        AssertThat(Trade.Toxels).IsGreater(0);
    }

    [TestCase]
    public void SomebodyWithSeveralJobsSellsWhenThereIsNothingToMake()
    {
        _town.Give("bread", 200);
        Sales.SetForSale(Bread, true);
        Worker worker = _town.AddWorker(Jobs.Merchant).Worker;
        worker.SetJob("Baker", isOn: true);
        _town.TickUntil(() => Trade.Toxels > 0, 60.0);
        AssertThat(Trade.Toxels).IsGreater(0);
    }

    [TestCase]
    public void MerchantsWaitWhilePricesAreLow()
    {
        _town.Give("bread", 200);
        Sales.SetForSale(Bread, true);
        Trade.Prices.Sell(Bread, 30);
        Worker merchant = _town.AddWorker(Jobs.Merchant).Worker;
        _town.TickFor(5.0);
        AssertThat(merchant.Status).IsEqual("The prices are low for now");
        Trade.Prices.Tick(600.0);
        _town.TickUntil(() => Trade.Toxels > 0, 60.0);
        AssertThat(Trade.Toxels).IsGreater(0);
    }

    [TestCase]
    public void AMerchantSaysWhatIsMissing()
    {
        Worker merchant = _town.AddWorker(Jobs.Merchant).Worker;
        _town.TickFor(1.0);
        AssertThat(merchant.Status).IsEqual("Nothing is marked for sale in the town screen");
    }

    [TestCase]
    public void IsTheSameAfterASave()
    {
        Sales.SetForSale(Bread, true);
        TownState saved = TestSave.Reload(_town.Town.GetState());
        AssertThat(saved.Sales.ItemIds.ToArray()).ContainsExactly("bread");
        Sales.SetForSale(Bread, false);
        Sales.Restore(saved.Sales);
        AssertThat(Sales.IsForSale(Bread)).IsTrue();
    }
}
