using System.Linq;
using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class WorkforceTest
{
    private const string Trade = "Baker";

    private Villagers _villagers = null!;
    private Workforce _workforce = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _villagers = new SampleTown(villagerCount: 2).Villagers;
        foreach (Villager villager in _villagers.All)
        {
            villager.Worker.ChangeJob(Jobs.None);
        }
        _workforce = new Workforce(_villagers);
    }

    [AfterTest]
    public void AfterTest() => _villagers.Free();

    [TestCase]
    public void AJobGoesToSomebodyWithoutOne()
    {
        AssertThat(_workforce.Add(Trade)).IsTrue();
        AssertThat(_workforce.Count(Trade)).IsEqual(1);
        AssertThat(_workforce.Count(Jobs.None)).IsEqual(1);
    }

    [TestCase]
    public void NobodyChangesJobWhenEverybodyHasOne()
    {
        _workforce.Add(Jobs.Builder);
        _workforce.Add(Jobs.Builder);
        AssertThat(_workforce.Add(Trade)).IsFalse();
        AssertThat(_workforce.Count(Jobs.Builder)).IsEqual(2);
    }

    [TestCase]
    public void TheBestGetsTheJobFirstAndLosesItLast()
    {
        Worker best = _villagers.All[1].Worker;
        best.Skills.Practice(Trade, Skills.MaxStars * Skills.SecondsPerStar);
        _workforce.Add(Trade);
        AssertThat(best.Job).IsEqual(Trade);
        _workforce.Add(Trade);
        _workforce.Remove(Trade);
        AssertThat(best.Job).IsEqual(Trade);
    }

    [TestCase]
    public void TellsWhySomebodyWaits()
    {
        _workforce.Add(Trade);
        AssertThat(_workforce.FindReasonToWait(Trade)).IsNull();
        Worker worker = _villagers.All.Single(villager => villager.Worker.Job == Trade).Worker;
        worker.Start(ErrandChoice.None("No wheat"));
        worker.Tick(1.0);
        AssertThat(_workforce.FindReasonToWait(Trade)).IsEqual("No wheat");
        AssertThat(_workforce.SumTimeUse(Trade).Waiting).IsEqual(1.0);
    }

    [TestCase]
    public void TakingAJobLeavesSomebodyWithoutOne()
    {
        _workforce.Add(Trade);
        AssertThat(_workforce.Remove(Trade)).IsTrue();
        AssertThat(_workforce.Remove(Trade)).IsFalse();
        AssertThat(_workforce.Count(Jobs.None)).IsEqual(2);
    }

    [TestCase]
    public void SomebodyWithSeveralJobsCountsInEach()
    {
        Worker worker = _villagers.All[0].Worker;
        worker.SetJob(Trade, isOn: true);
        worker.SetJob(Jobs.Builder, isOn: true);
        AssertThat(_workforce.Count(Trade)).IsEqual(1);
        AssertThat(_workforce.Count(Jobs.Builder)).IsEqual(1);
        AssertThat(_workforce.Count(Jobs.None)).IsEqual(1);
        _workforce.Remove(Trade);
        AssertThat(worker.Jobs).ContainsExactly(Jobs.Builder);
        _workforce.Remove(Jobs.Builder);
        AssertThat(worker.Jobs).ContainsExactly(Jobs.None);
    }

    [TestCase]
    public void HelpingEverywhereReplacesTheOtherJobs()
    {
        Worker worker = _villagers.All[0].Worker;
        worker.SetJob(Trade, isOn: true);
        worker.SetJob(Jobs.Any, isOn: true);
        AssertThat(worker.Jobs).ContainsExactly(Jobs.Any);
        worker.SetJob(Trade, isOn: true);
        AssertThat(worker.Jobs).ContainsExactly(Trade);
    }
}
