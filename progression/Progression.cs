using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Tracks the stage of the game that the player has reached. A goal that was met once stays met.</summary>
/// <param name="stages">All the stages, in order.</param>
/// <param name="count">Returns how much of the goal's target the player has now. It is never called for deeds, which are reported with Report().</param>
/// <param name="betterRecipes">The better recipes, in the order in which the player finds them.</param>
public class Progression(IReadOnlyList<Stage> stages, IReadOnlyList<Recipe> betterRecipes, Func<Goal, int> count)
{
    public const string FinishedText = "You reached the end of this version. The town is yours!";
    public const string FellTree = "fell_tree";
    public const string Eat = "eat";

    private const string DataDir = "res://progression/data";
    private const double SecondsBetweenChecks = 1.0;

    public event Action<Stage>? StageFinished;

    /// <summary>Null when the player has finished the last stage.</summary>
    public Stage? CurrentStage => stages.ElementAtOrDefault(_stageIndex);

    public IReadOnlyList<Stage> FinishedStages => stages.Take(_stageIndex).ToList();
    /// <summary>The stages after the current one.</summary>
    public IReadOnlyList<Stage> NextStages => stages.Skip(_stageIndex + 1).ToList();

    private int _stageIndex;
    private readonly HashSet<int> _metGoals = [];
    private readonly HashSet<string> _learnedRecipes = [];
    private double _secondsToCheck;

    public static IReadOnlyList<Stage> LoadStages() => DataFolder.Load<Stage>(DataDir).OrderBy(stage => stage.Order).ToList();

    public ProgressionState GetState() => new(_stageIndex, _metGoals.ToList(), _learnedRecipes.ToList());

    public void Restore(ProgressionState state)
    {
        _stageIndex = Mathf.Clamp(state.StageIndex, 0, stages.Count);
        _metGoals.Clear();
        _metGoals.UnionWith(state.MetGoals);
        _learnedRecipes.Clear();
        _learnedRecipes.UnionWith(state.LearnedRecipes);
    }

    /// <summary>Whether a goal of the current stage is met.</summary>
    public bool IsMet(int goalIndex) => _metGoals.Contains(goalIndex);

    public int CountFor(Goal goal) => goal.Kind == GoalKind.Deed ? 0 : count(goal);

    public bool IsUnlocked(Recipe recipe) => recipe.Improves is Recipe usual
        ? _learnedRecipes.Contains(recipe.Id) && IsUnlocked(usual)
        : !stages.Skip(_stageIndex).Any(stage => stage.UnlockedRecipes.Contains(recipe));

    /// <summary>Whether the player can open a screen. A screen that no stage unlocks is there from the start.</summary>
    /// <param name="action">The action of the key that opens it, such as "toggle_town".</param>
    public bool IsScreenUnlocked(string action) => !stages.Skip(_stageIndex).Any(stage => stage.UnlockedScreens.Contains(action));

    /// <summary>
    /// Gives the player the next better recipe. They can use it once the usual recipe is unlocked too. Null
    /// if they already know them all.
    /// </summary>
    public Recipe? LearnBetterRecipe()
    {
        Recipe? next = betterRecipes.FirstOrDefault(recipe => !_learnedRecipes.Contains(recipe.Id));
        if (next != null)
        {
            _learnedRecipes.Add(next.Id);
        }
        return next;
    }

    public int CountLearnedRecipes() => _learnedRecipes.Count;

    /// <summary>How many better recipes exist in the game.</summary>
    public int CountBetterRecipes() => betterRecipes.Count;

    /// <summary>Call it when the player does something that can be a goal.</summary>
    public void Report(string deed) => Check(goal => goal.Kind == GoalKind.Deed && goal.Target == deed);

    public void Tick(double delta)
    {
        _secondsToCheck -= delta;
        if (_secondsToCheck > 0.0)
            return;
        _secondsToCheck = SecondsBetweenChecks;
        Check(goal => goal.Kind != GoalKind.Deed && count(goal) >= goal.Count);
    }

    private void Check(Func<Goal, bool> isMetNow)
    {
        if (CurrentStage is not Stage stage)
            return;
        for (int index = 0; index < stage.Goals.Length; index++)
        {
            if (!IsMet(index) && isMetNow(stage.Goals[index]))
            {
                _metGoals.Add(index);
            }
        }
        if (_metGoals.Count == stage.Goals.Length)
        {
            FinishStage();
        }
    }

    /// <summary>Goes to the next stage, even if some goals aren't met.</summary>
    public void FinishStage()
    {
        if (CurrentStage is not Stage stage)
            return;
        _stageIndex += 1;
        _metGoals.Clear();
        StageFinished?.Invoke(stage);
    }
}
