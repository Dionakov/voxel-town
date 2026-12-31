using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class TownProblemsTest
{
    private static readonly Vector3I Bed = new(5, 1, 5);

    private TestTown _town = null!;

    [BeforeTest]
    public void BeforeTest() => _town = new TestTown();

    [AfterTest]
    public void AfterTest() => _town.Free();

    [TestCase]
    public void ATownWhereEverybodyHelpsHasNoProblem()
    {
        _town.AddWorker(Jobs.Any, Bed);
        AssertThat(ListKinds()).IsEmpty();
    }

    [TestCase]
    public void AGoodThatIsUsedUpIsAProblem()
    {
        _town.AddWorker(Jobs.Any, Bed);
        _town.Town.Production.AddUsed("bread", 3);
        AssertThat(_town.Town.Problems.List().Single().Title).IsEqual("No bread left");
        _town.Give("bread", 1);
        AssertThat(ListKinds()).IsEmpty();
    }

    [TestCase]
    public void SomebodyMustDoTheJobsThatHaveAGoal()
    {
        _town.AddWorker("Miner", Bed);
        AssertThat(ListJobs()).Contains("Baker").NotContains("Miner");
        _town.AddWorker(Jobs.Any, Bed);
        AssertThat(ListJobs()).IsEmpty();
    }

    [TestCase]
    public void StarvingPeopleComeBeforeThoseWithoutABed()
    {
        Villager villager = _town.AddWorker(Jobs.Any);
        villager.Worker.Needs.Restore(food: 0.0, rest: 100.0);
        AssertThat(ListKinds()).ContainsExactly(ProblemKind.Starving, ProblemKind.NoBed);
    }

    private IEnumerable<ProblemKind> ListKinds() => _town.Town.Problems.List().Select(problem => problem.Kind);

    private IEnumerable<string?> ListJobs() => _town.Town.Problems.List().Where(problem => problem.Kind == ProblemKind.NobodyWorks).Select(problem => problem.Job);
}
