using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class CrewsTest
{
    private TestTown _town = null!;
    private Crews _crews = null!;
    private CrewType _woodCrew = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _town = new TestTown();
        _town.Blocks.Set(new Vector3I(6, 1, 0), "carpentry_bench");
        _crews = _town.Town.Crews;
        _woodCrew = _crews.Types.Single(crew => crew.Jobs.Contains("Carpenter"));
    }

    [AfterTest]
    public void AfterTest() => _town.Free();

    [TestCase]
    public void EveryTradeIsInOneCrew()
    {
        string[] jobs = _town.Town.Goals.Jobs.Except([Jobs.None, Jobs.Any]).Order().ToArray();
        AssertThat(_crews.Types.SelectMany(crew => crew.Jobs).Order().ToArray()).ContainsExactly(jobs);
    }

    [TestCase]
    public void AJobBelongsToACrewEvenWithoutMembers()
    {
        AssertThat(_crews.FindFor(_town.AddWorker("Carpenter").Worker)).IsEqual(_woodCrew);
        AssertThat(_crews.FindFor(_town.AddWorker(Jobs.Any).Worker)).IsNull();
    }

    [TestCase]
    public void SomebodyNewGetsTheJobThatNeedsHandsMost()
    {
        _town.Give("log", 40);
        _town.AddWorker(Jobs.None);
        AssertThat(_crews.Add(_woodCrew)).IsTrue();
        AssertThat(_town.Villagers.All[0].Worker.Job).IsEqual("Carpenter");
        AssertThat(_crews.Add(_woodCrew)).AppendFailureMessage("nobody is free").IsFalse();
    }

    [TestCase]
    public void AForemanMovesWhoeverHasNothingToDo()
    {
        Villager worker = AddMember();
        Villager foreman = AddMember();
        _crews.ChooseForeman(_woodCrew, foreman);
        worker.Worker.ChangeJob("Woodcutter", _woodCrew.Id);
        _town.Give("log", 100);
        TickFor(seconds: 30.0);
        AssertThat(worker.Worker.Job).IsEqual("Carpenter");
        AssertThat(_town.CountStock("planks")).IsGreater(0);
        AssertThat(foreman.Worker.Job).IsEqual(Jobs.Foreman);
    }

    [TestCase]
    public void AForemanSendsTheMostSkilledFirst()
    {
        Villager[] workers = [AddMember(), AddMember(), AddMember()];
        _crews.ChooseForeman(_woodCrew, AddMember());
        foreach (Villager worker in workers)
        {
            worker.Worker.ChangeJob("Woodcutter", _woodCrew.Id);
        }
        workers[1].Worker.Skills.Practice("Carpenter", Skills.SecondsPerStar);
        _town.Give("log", 100);
        TickFor(seconds: 7.0);
        AssertThat(workers.Single(worker => worker.Worker.Job != "Woodcutter") == workers[1]).IsTrue();
    }

    [TestCase]
    public void WithoutAForemanEverybodyKeepsTheirJob()
    {
        Villager worker = AddMember();
        worker.Worker.ChangeJob("Woodcutter", _woodCrew.Id);
        _town.Give("log", 100);
        TickFor(seconds: 30.0);
        AssertThat(worker.Worker.Job).IsEqual("Woodcutter");
    }

    [TestCase]
    public void AForemanVisitsTheCrew()
    {
        Villager foreman = AddMember();
        _crews.ChooseForeman(_woodCrew, foreman);
        TickFor(seconds: 1.0);
        AssertThat(foreman.Worker.Status).IsEqual("Waiting for people in the crew");
        AddMember();
        TickFor(seconds: 3.0);
        AssertThat(foreman.Worker.Status).IsEqual("Checking on Ada");
    }

    [TestCase]
    public void ANewForemanReplacesTheOther()
    {
        Villager first = AddMember();
        Villager second = AddMember();
        _crews.ChooseForeman(_woodCrew, first);
        _crews.ChooseForeman(_woodCrew, second);
        AssertThat(_crews.FindForeman(_woodCrew) == second).IsTrue();
        AssertThat(first.Worker.Job).IsNotEqual(Jobs.Foreman);
        AssertThat(first.Worker.CrewId).IsEqual(_woodCrew.Id);
    }

    [TestCase]
    public void TheForemanLeavesLast()
    {
        Villager foreman = AddMember();
        Villager worker = AddMember();
        _crews.ChooseForeman(_woodCrew, foreman);
        _crews.Remove(_woodCrew);
        AssertThat(worker.Worker.Job).IsEqual(Jobs.None);
        AssertThat(_crews.ListMembers(_woodCrew).Single() == foreman).IsTrue();
    }

    [TestCase]
    public void AJobFromThePlayerTakesSomebodyOutOfTheCrew()
    {
        Villager worker = AddMember();
        worker.Worker.ChangeJob("Miner");
        AssertThat(_crews.ListMembers(_woodCrew).Count).IsEqual(0);
    }

    [TestCase]
    public void SomebodyKeepsTheirToolForAJobWithoutOne()
    {
        CrewType foodCrew = _crews.Types.Single(crew => crew.Jobs.Contains("Farmer"));
        Villager worker = _town.AddWorker("Farmer");
        worker.Worker.ChangeTool(TestContent.Items.Get("iron_hoe"));
        worker.Worker.ChangeJob("Miller", foodCrew.Id);
        TickFor(seconds: 1.0);
        AssertThat(worker.Worker.Tool != null).IsTrue();
        worker.Worker.ChangeJob("Miller");
        TickFor(seconds: 1.0);
        AssertThat(worker.Worker.Tool == null).IsTrue();
    }

    [TestCase]
    public void ASaveKeepsTheCrew()
    {
        WorkerState state = AddMember().Worker.GetState();
        AssertThat(TestSave.Reload(state).CrewId).IsEqual(_woodCrew.Id);
    }

    private Villager AddMember()
    {
        Villager villager = _town.AddWorker(Jobs.None);
        _crews.Join(_woodCrew, villager.Worker);
        return villager;
    }

    private void TickFor(double seconds) => _town.TickUntil(() =>
    {
        _crews.Tick(1.0 / 60.0);
        return false;
    }, seconds);
}
