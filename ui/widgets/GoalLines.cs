using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Creates a line for each goal of the current stage, with a tick or the progress so far.</summary>
public static class GoalLines
{
    public static IEnumerable<Control> Create(Progression progression) =>
        progression.CurrentStage?.Goals.Select((goal, index) => CreateLine(progression, goal, progression.IsMet(index))) ?? [];

    private static HBoxContainer CreateLine(Progression progression, Goal goal, bool isMet) =>
        Widgets.CheckLine(goal.Text, isMet, goal.Count > 1 && !isMet ? $"{progression.CountFor(goal)}/{goal.Count}" : "");
}
