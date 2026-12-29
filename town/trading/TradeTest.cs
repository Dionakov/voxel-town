using System.Linq;
using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class TradeTest
{
    private static readonly ItemDefinition Log = TestContent.Items.Get("log");
    private static readonly Traits AllTraits = Traits.Load();

    private Purse _purse = null!;
    private Trade _trade = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _purse = new Purse();
        _trade = CreateTrade(_purse);
        _trade.OfferFirstPeople();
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
    public void HiringSomebodyCostsMoneyAndTakesThemOffTheList()
    {
        Person hired = _trade.ForHire[0];
        AssertThat(_trade.CanPay(1000)).IsFalse();
        _purse.Earn(1005);
        AssertThat(_trade.CanPay(1000)).IsTrue();
        AssertThat(_trade.Hire(0, price: 1000)).IsEqual(hired);
        AssertThat(_trade.Toxels).IsEqual(5);
        AssertThat(_trade.ForHire.Contains(hired)).IsFalse();
        AssertThat(_trade.ForHire.Count).IsEqual(2);
    }

    [TestCase]
    public void PeopleForHireKeepComingUntilTheListIsFullAndNobodyLeaves()
    {
        Person[] first = _trade.ForHire.ToArray();
        TickPeople(count: 1);
        AssertThat(_trade.ForHire.Count).IsEqual(4);
        TickPeople(count: 20);
        AssertThat(_trade.ForHire.Count).IsEqual(Trade.MaxForHire);
        AssertThat(_trade.ForHire.Take(first.Length).SequenceEqual(first)).IsTrue();
        AssertThat(_trade.ForHire.Select(person => person.Name).Distinct().Count()).IsEqual(Trade.MaxForHire);
    }

    [TestCase]
    public void TheNextPersonIsOfTheKindThatIsMissing()
    {
        _purse.Earn(5000);
        _trade.Hire(1, price: 750);
        TickPeople(count: 1);
        AssertThat(AllTraits.Find(_trade.ForHire[^1].TraitId)!.Kind).IsEqual(TraitKind.Drawback);
    }

    [TestCase]
    public void IsTheSameAfterASave()
    {
        _trade.Sell(Log, 10);
        Trade loaded = CreateTrade(new Purse());
        loaded.Restore(TestSave.Reload(_trade.GetState()));
        AssertThat(loaded.Toxels).IsEqual(_trade.Toxels);
        AssertThat(loaded.Prices.Quote(Log, 5)).IsEqual(_trade.Prices.Quote(Log, 5));
        AssertThat(loaded.ForHire.SequenceEqual(_trade.ForHire)).IsTrue();
    }

    private void TickPeople(int count)
    {
        for (int index = 0; index < count; index++)
        {
            _trade.Tick(Trade.SecondsBetweenPeople, []);
        }
    }

    private static Trade CreateTrade(Purse purse) => new(new PriceBook(), new PeopleMaker(AllTraits, VillagerSkins.Load(), new SeededRandom(1)), purse);
}
