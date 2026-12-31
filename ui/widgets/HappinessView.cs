using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows how happy somebody is, what it changes, and the reasons one below the other.</summary>
public static class HappinessView
{
    public static Control Create(Happiness happiness)
    {
        VBoxContainer lines = new();
        lines.AddThemeConstantOverride("separation", 0);
        lines.AddChild(Widgets.Paragraph($"{DescribePoints(happiness)}: {happiness.DescribeSpeed()}"));
        foreach (HappinessCause cause in happiness.Causes)
        {
            lines.AddChild(Widgets.Paragraph($"{cause.Points:+0;-0;0}  {cause.Text}", Widgets.SmallFontSize, ChooseColor(cause.Points)));
        }
        return lines;
    }

    /// <summary>The same as a text, for a tooltip.</summary>
    public static string Describe(Happiness happiness) => string.Join('\n', happiness.Causes.Select(cause => $"{cause.Points:+0;-0;0}  {cause.Text}").Prepend(happiness.DescribeSpeed()));

    private static string DescribePoints(Happiness happiness) => $"Happiness {happiness.Points} of {Happiness.Max}";

    private static Color ChooseColor(int points) => points switch
    {
        > 0 => Widgets.Good,
        < 0 => Widgets.Bad,
        _ => Widgets.Muted,
    };
}
