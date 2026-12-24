using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class DistantWorkTest
{
    private const double SecondsPerDay = TimeOfDay.DefaultDayLengthSeconds;

    private TestTown _town = null!;
    private DistantWork _work = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _town = new TestTown();
        _work = new DistantWork(_town.Town.Production, _town.Town.Chests, _town.Town.Goals, _town.Towns.Purse, TestContent.Items);
    }

    [AfterTest]
    public void AfterTest() => _town.Free();

    [TestCase]
    public void TheStockChangesAsInTheLastDay()
    {
        _town.Give("wheat", 50);
        _town.Town.Production.AddMade("bread", 12);
        _town.Town.Production.AddUsed("bread", 2);
        _town.Town.Production.AddUsed("wheat", 6);
        _work.Tick(SecondsPerDay + 1.0);
        AssertThat(_town.CountStock("bread")).IsEqual(10);
        AssertThat(_town.CountStock("wheat")).IsEqual(44);
        IReadOnlyDictionary<ItemDefinition, int> changes = _work.TakeChanges();
        AssertThat(changes[TestContent.Items.Get("bread")]).IsEqual(10);
        AssertThat(changes[TestContent.Items.Get("wheat")]).IsEqual(-6);
        AssertThat(_work.TakeChanges().Count).IsEqual(0);
    }

    [TestCase]
    public void MerchantsEarnAsInTheLastDay()
    {
        _town.Town.Production.AddMade(Purse.CurrencyId, 240);
        _work.Tick(SecondsPerDay / 2.0 + 1.0);
        AssertThat(_town.Towns.Purse.Toxels).IsEqual(120);
        AssertThat(_work.TakeChanges().Count).IsEqual(0);
    }

    [TestCase]
    public void TheStockStaysBetweenNothingAndTheGoal()
    {
        _town.Give("wheat", 3);
        _town.Town.Goals.SetGoal(_town.Town.Goals.Tasks.Single(task => task.Id == "bread"), 15);
        _town.Town.Production.AddMade("bread", 24);
        _town.Town.Production.AddUsed("wheat", 24);
        _work.Tick(SecondsPerDay * 5.0);
        AssertThat(_town.CountStock("bread")).IsEqual(15);
        AssertThat(_town.CountStock("wheat")).IsEqual(0);
    }

    [TestCase]
    public void AMessageTellsThePlayerWhoComesBack()
    {
        _town.AddWorker(Jobs.None);
        _town.Town.Production.AddMade("bread", 24);
        IReadOnlyDictionary<ItemDefinition, int>? told = null;
        _town.Town.PlayerCameBack += changes => told = changes;
        _town.IsLoaded = false;
        _town.Town.Tick(SecondsPerDay / 2.0 + 1.0);
        AssertThat(told == null).IsTrue();
        AssertThat(_town.Town.Production.CountMade("bread")).AppendFailureMessage("not forgotten").IsEqual(24);
        _town.IsLoaded = true;
        _town.Town.Tick(1.0);
        AssertThat(told!.Values.Single()).IsEqual(12);
    }
}
