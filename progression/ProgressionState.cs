using System.Collections.Generic;

namespace VoxelTown;

/// <summary>What a save keeps about the stages and their goals.</summary>
/// <param name="MetGoals">The indexes of the goals of the current stage that are met.</param>
/// <param name="LearnedRecipes">The ids of the better recipes that the player learned from old plans.</param>
public sealed record ProgressionState(int StageIndex, IReadOnlyList<int> MetGoals, IReadOnlyList<string> LearnedRecipes);
