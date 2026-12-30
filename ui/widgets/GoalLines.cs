using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Creates a line for each goal of a stage, with a tick or the progress so far.</summary>
public static class GoalLines
{
    /// <summary>The goals of the current stage. Pointing at one that has a question mark shows how to meet it.</summary>
    public static IEnumerable<Control> Create(Progression progression) =>
        progression.CurrentStage?.Goals.Select((goal, index) => AddDetails(CreateLine(progression, goal, progression.IsMet(index)), goal)) ?? [];

    /// <summary>Creates only the lines of the goals that are left, for the small panel over the game.</summary>
    public static IEnumerable<Control> CreateLeft(Progression progression) =>
        progression.CurrentStage?.Goals.Where((_, index) => !progression.IsMet(index)).Select(goal => CreateLine(progression, goal, isMet: false)) ?? [];

    /// <summary>Creates the lines of a stage that the player has finished.</summary>
    public static IEnumerable<Control> CreateFinished(Stage stage) => stage.Goals.Select(goal => Widgets.CheckLine(goal.Text, isDone: true));

    private static HBoxContainer AddDetails(HBoxContainer line, Goal goal)
    {
        line.TooltipText = goal.Details;
        return goal.Details == "" ? line : line.Row(Widgets.Text("?", Widgets.SmallFontSize, Widgets.Idle));
    }

    private static HBoxContainer CreateLine(Progression progression, Goal goal, bool isMet) =>
        Widgets.CheckLine(goal.Text, isMet, goal.Count > 1 && !isMet ? $"{progression.CountFor(goal)}/{goal.Count}" : "");
}
