using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class ProductionLogTest
{
    private const double SecondsPerDay = 2400.0;

    [TestCase]
    public void CountsTheLastDayOnly()
    {
        ProductionLog log = new(SecondsPerDay);
        log.AddMade("bread", 2);
        log.Tick(SecondsPerDay / 2.0);
        log.AddMade("bread", 3);
        log.AddUsed("bread", 1);
        AssertThat(log.CountMade("bread")).IsEqual(5);
        log.Tick(SecondsPerDay * 0.6);
        AssertThat(log.CountMade("bread")).IsEqual(3);
        AssertThat(log.CountUsed("bread")).IsEqual(1);
        log.Tick(SecondsPerDay);
        AssertThat(log.CountMade("bread")).IsEqual(0);
    }

    [TestCase]
    public void IsTheSameAfterASave()
    {
        ProductionLog log = new(SecondsPerDay);
        log.AddMade("bread", 2);
        log.Tick(SecondsPerDay * 0.9);
        log.AddUsed("wheat", 4);
        ProductionLog loaded = new(SecondsPerDay);
        loaded.Restore(ProductionState.Import(Json.ParseString(Json.Stringify(log.GetState().Export())).AsGodotDictionary()));
        AssertThat(loaded.CountMade("bread")).IsEqual(2);
        AssertThat(loaded.CountUsed("wheat")).IsEqual(4);
        loaded.Tick(SecondsPerDay * 0.2);
        AssertThat(loaded.CountMade("bread")).IsEqual(0);
    }
}
