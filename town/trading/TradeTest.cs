using System.Linq;
using GdUnit4;
using Godot;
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
        _trade.FillForHire([]);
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
    public void SomebodyOfTheSameKindReplacesWhoIsHired()
    {
        Person hired = _trade.ForHire[0];
        Trait trait = AllTraits.Find(hired.TraitId)!;
        AssertThat(_trade.CanPay(trait)).IsFalse();
        _purse.Earn(trait.Cost + 5);
        AssertThat(_trade.CanPay(trait)).IsTrue();
        AssertThat(_trade.Hire(0, trait, [])).IsEqual(hired);
        AssertThat(_trade.Toxels).IsEqual(5);
        AssertThat(_trade.ForHire[0].Name).IsNotEqual(hired.Name);
        AssertThat(AllTraits.Find(_trade.ForHire[0].TraitId)!.Kind).IsEqual(TraitKind.Ordinary);
    }

    [TestCase]
    public void IsTheSameAfterASave()
    {
        _trade.Sell(Log, 10);
        Trade loaded = CreateTrade(new Purse());
        loaded.Restore(TradeState.Import(Json.ParseString(Json.Stringify(_trade.GetState().Export())).AsGodotDictionary()));
        AssertThat(loaded.Toxels).IsEqual(_trade.Toxels);
        AssertThat(loaded.Prices.Quote(Log, 5)).IsEqual(_trade.Prices.Quote(Log, 5));
        AssertThat(loaded.ForHire.SequenceEqual(_trade.ForHire)).IsTrue();
    }

    private static Trade CreateTrade(Purse purse) => new(new PriceBook(), new PeopleMaker(AllTraits, VillagerSkins.Load(), new SeededRandom(1)), purse);
}
