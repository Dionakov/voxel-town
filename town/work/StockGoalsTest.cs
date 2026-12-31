using System.Linq;
using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class StockGoalsTest
{
    private Chests _chests = null!;
    private StockGoals _goals = null!;
    private WorkTask _bread = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _chests = new Chests(new Fixtures(WorldEdits.None, _ => BlockId.Air), TestContent.Items);
        _goals = CreateGoals();
        _bread = _goals.Tasks.Single(task => task.Id == "bread");
    }

    [TestCase]
    public void EveryGoalIsZeroUntilThePlayerSetsIt()
    {
        AssertThat(_goals.Tasks.Sum(_goals.GetGoal)).IsEqual(0);
        _goals.SetGoal(_bread, 90);
        AssertThat(_goals.Tasks.Sum(_goals.GetGoal)).IsEqual(90);
    }

    [TestCase]
    public void ASaveKeepsTheGoals()
    {
        _goals.SetGoal(_bread, 90);
        StockGoals loaded = CreateGoals();
        loaded.Restore(TestSave.Reload(_goals.GetState()));
        AssertThat(loaded.GetGoal(_bread)).IsEqual(90);
    }

    [TestCase]
    public void FindsTheFirstTaskOfAJobThatHasNoGoal()
    {
        AssertThat(_goals.FindTaskWithoutGoal([Jobs.Builder])).IsNull();
        AssertThat(_goals.FindTaskWithoutGoal([Jobs.Builder, _bread.Job])).IsEqual(_bread);
        _goals.SetGoal(_bread, _bread.FirstGoal);
        AssertThat(_goals.FindTaskWithoutGoal([_bread.Job])).IsNull();
    }

    private StockGoals CreateGoals() => new(StockGoals.LoadTasks(), _chests, TestContent.Items);
}
