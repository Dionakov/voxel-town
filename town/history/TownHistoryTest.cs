using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class TownHistoryTest
{
    private const double SecondsPerDay = 2400.0;

    private int _villagers;
    private ProductionLog _production = null!;
    private TownHistory _history = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _villagers = 3;
        _production = new ProductionLog(SecondsPerDay);
        _history = CreateHistory();
    }

    [TestCase]
    public void RemembersEachFinishedDay()
    {
        _production.AddMade("bread", 5);
        Tick(days: 0.9);
        AssertThat(_history.Days.Count).IsEqual(0);
        Tick(days: 0.2);
        _villagers = 4;
        _production.AddMade("bread", 7);
        Tick(days: 1.0);
        AssertThat(_history.Days.Select(day => day.Villagers)).ContainsExactly(3, 4);
        AssertThat(_history.Days.Select(day => day.Made["bread"])).ContainsExactly(5, 7);
        AssertThat(_history.ListMade().Single() == "bread").IsTrue();
    }

    [TestCase]
    public void ForgetsTheOldestDays()
    {
        Tick(days: 1.0);
        _villagers = 9;
        Tick(days: TownHistory.MaxDays);
        AssertThat(_history.Days.Count).IsEqual(TownHistory.MaxDays);
        AssertThat(_history.Days[0].Villagers).IsEqual(9);
    }

    [TestCase]
    public void IsTheSameAfterASave()
    {
        _production.AddMade("bread", 5);
        Tick(days: 1.5);
        TownHistory loaded = CreateHistory();
        loaded.Restore(HistoryState.Import(Json.ParseString(Json.Stringify(_history.GetState().Export())).AsGodotDictionary()));
        AssertThat(loaded.Days.Single().Villagers).IsEqual(3);
        AssertThat(loaded.Days.Single().Made["bread"]).IsEqual(5);
        loaded.Tick(SecondsPerDay * 0.6);
        AssertThat(loaded.Days.Count).IsEqual(2);
    }

    private TownHistory CreateHistory() => new(() => _villagers, _production, SecondsPerDay);

    private void Tick(double days)
    {
        for (int hour = 0; hour < Mathf.RoundToInt(days * 100.0); hour++)
        {
            _history.Tick(SecondsPerDay / 100.0);
            _production.Tick(SecondsPerDay / 100.0);
        }
    }
}
