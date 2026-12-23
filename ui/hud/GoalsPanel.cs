using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>What to do next, in the corner of the screen.</summary>
public partial class GoalsPanel : PanelContainer
{
    private const double RefreshSeconds = 0.5;
    private const string FinishedText = "You reached the end of this version. The town is yours!";

    private readonly Progression _progression;
    private readonly Trade _trade;
    private readonly VBoxContainer _lines = new();
    private double _secondsToRefresh;

    public GoalsPanel(Progression progression, Trade trade)
    {
        _progression = progression;
        _trade = trade;
        Theme = GD.Load<Theme>("res://ui/theme/game_theme.tres");
        MouseFilter = MouseFilterEnum.Ignore;
        SelfModulate = new Color(1.0f, 1.0f, 1.0f, 0.7f);
        SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight, margin: 12);
        GrowHorizontal = GrowDirection.Begin;
        _lines.AddThemeConstantOverride("separation", 2);
        AddChild(_lines);
    }

    public override void _Process(double delta)
    {
        Visible = !GameScreen.IsAnyOpen(GetParent());
        _secondsToRefresh -= delta;
        if (_secondsToRefresh > 0.0)
            return;
        _secondsToRefresh = RefreshSeconds;
        Refresh();
    }

    private void Refresh()
    {
        _lines.Clear();
        AddLine($"{_trade.Toxels} Toxels", Widgets.Muted);
        if (_progression.CurrentStage is not Stage stage)
        {
            AddLine(FinishedText, Widgets.Good);
            return;
        }
        AddLine(stage.Name, Colors.White);
        foreach ((Goal goal, int index) in stage.Goals.Select((goal, index) => (goal, index)))
        {
            string progress = goal.Count > 1 && !_progression.IsMet(index) ? $" ({_progression.CountFor(goal)}/{goal.Count})" : "";
            AddLine($"{(_progression.IsMet(index) ? "+" : "-")} {goal.Text}{progress}", _progression.IsMet(index) ? Widgets.Good : Colors.White);
        }
    }

    private void AddLine(string text, Color color) => _lines.AddChild(Widgets.Text(text, Widgets.SmallFontSize, color));
}
