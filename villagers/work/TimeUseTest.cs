using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class TimeUseTest
{
    private TestTown _town = null!;

    [BeforeTest]
    public void BeforeTest() => _town = new TestTown();

    [AfterTest]
    public void AfterTest() => _town.Free();

    [TestCase]
    public void TheSharesMakeAWhole()
    {
        TimeUse use = TimeUse.Sum([new TimeUse(30.0, 10.0, 0.0), new TimeUse(0.0, 20.0, 40.0)]);
        AssertThat(use.GetShare(Activity.AtWork)).IsEqual(0.3);
        AssertThat(use.GetShare(Activity.OnTheWay)).IsEqual(0.3);
        AssertThat(use.GetShare(Activity.Waiting)).IsEqual(0.4);
        AssertThat(new TimeUse().GetShare(Activity.AtWork)).IsEqual(0.0);
    }

    [TestCase]
    public void TheLastMinutesCountMoreThanTheHourBefore()
    {
        TimeUse use = Enumerable.Range(0, 3600).Aggregate(new TimeUse(), (use, _) => use.Add(Activity.Waiting, 1.0));
        use = Enumerable.Range(0, 300).Aggregate(use, (total, _) => total.Add(Activity.AtWork, 1.0));
        AssertThat(use.GetShare(Activity.AtWork)).IsGreater(0.6);
    }

    [TestCase]
    public void AVillagerWithNothingToDoWaits()
    {
        Worker worker = _town.AddWorker("Carpenter").Worker;
        _town.TickFor(20.0);
        AssertThat(worker.TimeUse.GetShare(Activity.Waiting)).IsGreater(0.9);
    }

    [TestCase]
    public void AFarBenchMeansMoreTimeOnTheWay()
    {
        AssertThat(MeasureWay(new Vector3I(20, 1, 0))).IsGreater(MeasureWay(new Vector3I(3, 1, 0)) + 0.15);
    }

    [TestCase]
    public void MealsAndSleepDontCount()
    {
        _town.Give("bread", 20);
        Worker worker = _town.AddWorker(Jobs.Builder).Worker;
        worker.Restore(worker.GetState() with { Food = 5.0 }, TestContent.Items);
        _town.TickUntil(() => worker.Status == "Eating", 5.0);
        _town.TickUntil(() => worker.Status != "Eating", 60.0);
        AssertThat(worker.Needs.IsHungry).IsFalse();
        AssertThat(worker.TimeUse.Total).IsLess(0.5);
    }

    [TestCase]
    public void AnotherJobStartsFromZero()
    {
        Worker worker = _town.AddWorker("Carpenter").Worker;
        _town.TickFor(5.0);
        worker.ChangeJob("Baker");
        AssertThat(worker.TimeUse.Total).IsEqual(0.0);
    }

    /// <summary>Returns the share of the time that a carpenter spends walking when the bench is at that position.</summary>
    private static double MeasureWay(Vector3I bench)
    {
        TestTown town = new();
        town.Blocks.Set(bench, "carpentry_bench");
        town.Give("log", 60);
        Worker worker = town.AddWorker("Carpenter").Worker;
        town.TickFor(60.0);
        double share = worker.TimeUse.GetShare(Activity.OnTheWay);
        town.Free();
        return share;
    }
}
