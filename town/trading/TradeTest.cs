using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class TradeTest
{
    private static readonly ItemDefinition Log = TestContent.Items.Get("log");

    private Trade _trade = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _trade = CreateTrade();
    }

    [TestCase]
    public void SellingLowersThePriceOfThatItemOnly()
    {
        int first = _trade.Sell(Log, 10);
        int second = _trade.Sell(Log, 10);
        AssertThat(second).IsLess(first);
        AssertThat(_trade.Toxels).IsEqual(first + second);
        AssertThat(_trade.Prices.GetRatio(TestContent.Items.Get("apple"))).IsEqual(1.0);
    }

    [TestCase]
    public void AQuoteIsWhatASaleBrings()
    {
        int quote = _trade.Prices.Quote(Log, 30);
        AssertThat(_trade.Sell(Log, 30)).IsEqual(quote);
    }

    [TestCase]
    public void PricesHaveAFloorAndRecover()
    {
        _trade.Sell(Log, 500);
        AssertThat(_trade.Prices.GetRatio(Log)).IsEqual(PriceBook.LowestRatio);
        _trade.Prices.Tick(20.0 * 60.0);
        AssertThat(_trade.Prices.GetRatio(Log)).IsEqual(1.0);
    }

    [TestCase]
    public void IsTheSameAfterASave()
    {
        _trade.Sell(Log, 10);
        Trade loaded = CreateTrade();
        loaded.Restore(TestSave.Reload(_trade.GetState()));
        AssertThat(loaded.Toxels).IsEqual(_trade.Toxels);
        AssertThat(loaded.Prices.Quote(Log, 5)).IsEqual(_trade.Prices.Quote(Log, 5));
    }

    private static Trade CreateTrade() => new(new PriceBook(), new Purse());
}
