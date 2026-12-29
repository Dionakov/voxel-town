using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class SalesTest
{
    private static readonly ItemDefinition Bread = TestContent.Items.Get("bread");

    private TestTown _town = null!;

    private Sales Sales => _town.Town.Sales;
    private Trade Trade => _town.Town.Trade;

    [BeforeTest]
    public void BeforeTest() => _town = new TestTown();

    [AfterTest]
    public void AfterTest() => _town.Free();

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
}
