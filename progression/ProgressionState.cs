using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>What a save keeps about the stages and their goals.</summary>
/// <param name="MetGoals">The indexes of the goals of the current stage that are met.</param>
/// <param name="LearnedRecipes">The ids of the better recipes that the player learned from old plans.</param>
public sealed record ProgressionState(int StageIndex, IReadOnlyList<int> MetGoals, IReadOnlyList<string> LearnedRecipes)
{
    public Godot.Collections.Dictionary Export() => new()
    {
        ["stage"] = StageIndex,
        ["met_goals"] = MetGoals.ToArray(),
        ["learned_recipes"] = LearnedRecipes.ToArray(),
    };

    public static ProgressionState Import(Godot.Collections.Dictionary data) => new(
        data.GetValueOrDefault("stage", 0),
        data.GetValueOrDefault("met_goals", new Godot.Collections.Array()).Where(index => index.IsNumber()).Select(index => index.AsInt32()).ToList(),
        data.GetValueOrDefault("learned_recipes", new Godot.Collections.Array()).Select(id => id.AsString()).ToList());
}
