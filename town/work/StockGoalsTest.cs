using System.Linq;
using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class StockGoalsTest
{
    private Chests _chests = null!;
    private int _villagers;
    private StockGoals _goals = null!;
    private WorkTask _bread = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _chests = new Chests(new Fixtures(WorldEdits.None, _ => BlockId.Air), TestContent.Items);
        _villagers = 1;
        _goals = CreateGoals();
        _bread = _goals.Tasks.Single(task => task.Id == "bread");
    }

    [TestCase]
    public void AGoalGrowsWithTheTownInWholeSteps()
    {
        AssertThat(_goals.GetGoal(_bread)).IsEqual(_bread.DefaultGoal);
        _villagers = 61;
        int goal = _goals.GetGoal(_bread);
        AssertThat(goal).IsBetween((int)(61 * _bread.GoalPerVillager), (int)(61 * _bread.GoalPerVillager) + StockGoals.GoalStep);
        AssertThat(goal % StockGoals.GoalStep).IsEqual(0);
    }

    [TestCase]
    public void AChosenGoalStaysUntilItIsForgotten()
    {
        _goals.SetGoal(_bread, 0);
        _villagers = 60;
        AssertThat(_goals.GetGoal(_bread)).IsEqual(0);
        _goals.ForgetGoal(_bread);
        AssertThat(_goals.GetGoal(_bread)).IsGreater(_bread.DefaultGoal);
    }

    [TestCase]
    public void ASaveKeepsOnlyWhatThePlayerChose()
    {
        _goals.SetGoal(_bread, 90);
        StockGoals loaded = CreateGoals();
        loaded.Restore(GoalsState.Import(_goals.GetState().Export()));
        AssertThat(loaded.GetGoal(_bread)).IsEqual(90);
        AssertThat(loaded.Tasks.Count(loaded.IsChosen)).IsEqual(1);
    }

    [TestCase]
    public void ASaveKeepsAChosenGoalThatIsEqualToTheDefault()
    {
        _goals.SetGoal(_bread, _bread.DefaultGoal);
        StockGoals loaded = CreateGoals();
        loaded.Restore(GoalsState.Import(_goals.GetState().Export()));
        _villagers = 61;
        AssertThat(loaded.GetGoal(_bread)).IsEqual(_bread.DefaultGoal);
    }

    private StockGoals CreateGoals() => new(StockGoals.LoadTasks(), _chests, TestContent.Items, () => _villagers);
}
