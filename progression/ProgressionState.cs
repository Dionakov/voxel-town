using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>What a save keeps about the goals.</summary>
/// <param name="MetGoals">Their places in the stage.</param>
/// <param name="LearnedRecipes">The ids of those from old plans.</param>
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
