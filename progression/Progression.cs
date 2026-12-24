using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Which stage the player is at. A goal that was met once stays met.</summary>
/// <param name="stages">First to last.</param>
/// <param name="count">How many of what a goal wants there are now. Never asked about deeds.</param>
/// <param name="betterRecipes">The ones to find, in that order.</param>
public class Progression(IReadOnlyList<Stage> stages, IReadOnlyList<Recipe> betterRecipes, Func<Goal, int> count)
{
    public const string FellTree = "fell_tree";
    public const string Eat = "eat";

    private const string DataDir = "res://progression/data";
    private const double SecondsBetweenChecks = 1.0;

    public event Action<Stage>? StageFinished;

    /// <summary>Null after the last one.</summary>
    public Stage? CurrentStage => stages.ElementAtOrDefault(_stageIndex);

    public IReadOnlyList<Stage> FinishedStages => stages.Take(_stageIndex).ToList();
    /// <summary>After the current one.</summary>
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

    /// <summary>Of the current stage.</summary>
    public bool IsMet(int goalIndex) => _metGoals.Contains(goalIndex);

    public int CountFor(Goal goal) => goal.Kind == GoalKind.Deed ? 0 : count(goal);

    public bool IsUnlocked(Recipe recipe) => recipe.Improves is Recipe usual
        ? _learnedRecipes.Contains(recipe.Id) && IsUnlocked(usual)
        : !stages.Skip(_stageIndex).Any(stage => stage.UnlockedRecipes.Contains(recipe));

    /// <summary>The next better recipe. It can be used once the usual one is unlocked. Null when the player knows all of them.</summary>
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

    /// <summary>All there are to find.</summary>
    public int CountBetterRecipes() => betterRecipes.Count;

    /// <summary>The player did something that a goal may wait for.</summary>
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

    /// <summary>Without waiting for its goals.</summary>
    public void FinishStage()
    {
        if (CurrentStage is not Stage stage)
            return;
        _stageIndex += 1;
        _metGoals.Clear();
        StageFinished?.Invoke(stage);
    }
}
