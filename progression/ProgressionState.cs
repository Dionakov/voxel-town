using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>What a save keeps about the goals.</summary>
/// <param name="MetGoals">Their places in the stage.</param>
public sealed record ProgressionState(int StageIndex, IReadOnlyList<int> MetGoals)
{
    public Godot.Collections.Dictionary Export() => new()
    {
        ["stage"] = StageIndex,
        ["met_goals"] = MetGoals.ToArray(),
    };

    public static ProgressionState Import(Godot.Collections.Dictionary data) => new(
        data.GetValueOrDefault("stage", 0),
        data.GetValueOrDefault("met_goals", new Godot.Collections.Array()).Where(index => index.IsNumber()).Select(index => index.AsInt32()).ToList());
}
