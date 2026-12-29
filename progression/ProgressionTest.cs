using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class ProgressionTest
{
    private static readonly Recipe Planks = GD.Load<Recipe>("res://crafting/data/planks.tres");

    private static readonly Recipe BetterPlanks = TestContent.Keep(new Recipe { Improves = Planks });

    private int _villagers;
    private Progression _progression = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _villagers = 0;
        _progression = CreateProgression();
    }

    [TestCase]
    public void AStageEndsWhenAllItsGoalsWereMetOnce()
    {
        _villagers = 2;
        _progression.Tick(1.0);
        _villagers = 0;
        AssertThat(_progression.IsMet(1)).IsTrue();
        AssertThat(_progression.IsUnlocked(Planks)).IsFalse();

        _progression.Report(Progression.Eat);
        AssertThat(_progression.CurrentStage!.Name).IsEqual("Second");
        AssertThat(_progression.IsMet(1)).IsFalse();
        AssertThat(_progression.IsUnlocked(Planks)).IsTrue();
    }

    [TestCase]
    public void AStageUnlocksScreens()
    {
        Progression progression = new([TestContent.Keep(new Stage { UnlockedScreens = ["toggle_town"] })], [], _ => 0);
        AssertThat(progression.IsScreenUnlocked("toggle_town")).IsFalse();
        AssertThat(progression.IsScreenUnlocked("toggle_map")).IsTrue();
        progression.FinishStage();
        AssertThat(progression.IsScreenUnlocked("toggle_town")).IsTrue();
    }

    [TestCase]
    public void TheNextStagesFollowTheCurrentOne()
    {
        AssertThat(_progression.FinishedStages.Count).IsEqual(0);
        AssertThat(_progression.NextStages.Single().Name).IsEqual("Second");
        _progression.FinishStage();
        AssertThat(_progression.FinishedStages.Single().Name).IsEqual("First");
        AssertThat(_progression.NextStages.Count).IsEqual(0);
    }

    [TestCase]
    public void NothingIsLeftAfterTheLastStage()
    {
        _villagers = 9;
        _progression.Report(Progression.Eat);
        _progression.Tick(1.0);
        _progression.Tick(1.0);
        AssertThat(_progression.CurrentStage).IsNull();
        _progression.Tick(1.0);
    }

    [TestCase]
    public void ABetterRecipeWaitsForTheUsualOne()
    {
        AssertThat(_progression.LearnBetterRecipe()).IsSame(BetterPlanks);
        AssertThat(_progression.LearnBetterRecipe()).IsNull();
        AssertThat(_progression.IsUnlocked(BetterPlanks)).IsFalse();
        _progression.FinishStage();
        AssertThat(_progression.IsUnlocked(BetterPlanks)).IsTrue();
        AssertThat(CreateProgression().IsUnlocked(BetterPlanks)).IsFalse();
    }

    [TestCase]
    public void IsTheSameAfterASave()
    {
        _progression.LearnBetterRecipe();
        _progression.Report(Progression.Eat);
        Progression loaded = CreateProgression();
        loaded.Restore(TestSave.Reload(_progression.GetState()));
        AssertThat(loaded.IsMet(0)).IsTrue();
        AssertThat(loaded.IsMet(1)).IsFalse();
        AssertThat(loaded.LearnBetterRecipe()).IsNull();
    }

    [TestCase]
    public void EveryGoalOfTheGameNamesSomethingThatExists()
    {
        HashSet<string> blocks = BlockRegistry.BlockTypes.Select(type => type.Key.ToString()).ToHashSet();
        IReadOnlyList<Stage> stages = Progression.LoadStages();
        AssertThat(stages.Count).IsGreater(0);
        foreach (Goal goal in stages.SelectMany(stage => stage.Goals))
        {
            bool exists = goal.Kind switch
            {
                GoalKind.Deed => goal.Target.ToString() is Progression.FellTree or Progression.Eat || blocks.Contains(goal.Target),
                GoalKind.Fixture or GoalKind.Building => blocks.Contains(goal.Target),
                GoalKind.Outposts => BlockRegistry.BlockTypes.Any(type => type.ResourceNode?.Kind == goal.Target),
                GoalKind.Stock or GoalKind.MadePerDay => TestContent.Items.Find(goal.Target) != null,
                _ => true,
            };
            AssertThat(exists).AppendFailureMessage(goal.Text).IsTrue();
        }
    }

    [TestCase]
    public void ANewPlayerOnlyKnowsWhatTheFirstHomeNeeds()
    {
        Progression progression = new(Progression.LoadStages(), [], _ => 0);
        IEnumerable<string> known = RecipeCatalog.Load().All.Where(progression.IsUnlocked).Select(recipe => recipe.OutputItemId.ToString());
        AssertThat(known).ContainsExactlyInAnyOrder("planks", "planks", "carpentry_bench", "bed", "table", "chair", "door");
    }

    [TestCase]
    public void AKnownRecipeNeverNeedsALockedOne()
    {
        Progression progression = new(Progression.LoadStages(), [], _ => 0);
        ILookup<string, Recipe> makers = RecipeCatalog.Load().All.ToLookup(recipe => recipe.OutputItemId.ToString());
        while (progression.CurrentStage != null)
        {
            foreach (Recipe recipe in makers.SelectMany(group => group).Where(progression.IsUnlocked))
            {
                IEnumerable<string> locked = recipe.Ingredients.Select(ingredient => ingredient.ItemId.ToString())
                    .Where(item => makers.Contains(item) && !makers[item].Any(progression.IsUnlocked));
                AssertThat(locked).AppendFailureMessage(recipe.Id).IsEmpty();
            }
            progression.FinishStage();
        }
    }

    private Progression CreateProgression() => new(
        [
            TestContent.Keep(new Stage { Name = "First", Goals = [new Goal { Target = Progression.Eat }, new Goal { Kind = GoalKind.Villagers, Count = 2 }], UnlockedRecipes = [Planks] }),
            TestContent.Keep(new Stage { Name = "Second", Goals = [new Goal { Kind = GoalKind.Villagers, Count = 3 }] }),
        ],
        [BetterPlanks],
        _ => _villagers);
}
