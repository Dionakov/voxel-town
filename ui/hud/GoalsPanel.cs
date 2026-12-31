using System;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows the state of the town and the goals that are left in this stage, in the corner of the screen.</summary>
public partial class GoalsPanel : PanelContainer
{
    private const double RefreshSeconds = 0.5;
    private const float Width = 330.0f;

    private static readonly (string Action, string Name)[] Keys =
    [
        ("toggle_inventory", "Bag"),
        ("toggle_town", "Town"),
        ("toggle_designs", "Designs"),
        ("toggle_map", "Map"),
        ("toggle_keys", "Keys"),
    ];

    private readonly Progression _progression;
    private readonly Town _town;
    private readonly TimeOfDay _timeOfDay;
    private readonly Func<string?> _getForecast;
    private readonly VBoxContainer _lines = new();
    private readonly HBoxContainer _keys = new() { Alignment = BoxContainer.AlignmentMode.Center };
    private double _secondsToRefresh;

    /// <param name="getForecast">What comes the next night. Null if nothing does.</param>
    public GoalsPanel(Progression progression, Town town, TimeOfDay timeOfDay, Func<string?> getForecast)
    {
        _progression = progression;
        _town = town;
        _timeOfDay = timeOfDay;
        _getForecast = getForecast;
        Theme = GD.Load<Theme>("res://ui/theme/game_theme.tres");
        MouseFilter = MouseFilterEnum.Ignore;
        SelfModulate = new Color(1.0f, 1.0f, 1.0f, 0.8f);
        CustomMinimumSize = new Vector2(Width, 0.0f);
        SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight, margin: 12);
        GrowHorizontal = GrowDirection.Begin;
        AddChild(new VBoxContainer().Row(_lines, new HSeparator(), _keys));
    }

    /// <summary>Shows the keys of the screens that the player can already open.</summary>
    private void RefreshKeys()
    {
        _keys.Clear();
        foreach ((string action, string name) in Keys.Where(key => _progression.IsScreenUnlocked(key.Action)))
        {
            _keys.Row(Widgets.KeyCap(KeyNames.Get(action)), Widgets.Text(name, Widgets.SmallFontSize, Widgets.Muted));
        }
    }

    public override void _Process(double delta)
    {
        _secondsToRefresh -= delta;
        if (_secondsToRefresh > 0.0)
            return;
        _secondsToRefresh = RefreshSeconds;
        Refresh();
    }

    private void Refresh()
    {
        RefreshKeys();
        _lines.Clear();
        _lines.AddChild(CreateSummary());
        if (_getForecast() is string forecast)
        {
            AddWarning(forecast, Widgets.Idle);
        }
        if (_town.Problems.List() is [{ Kind: ProblemKind.Starving or ProblemKind.RanOut } problem, ..])
        {
            AddWarning(problem.Title, Widgets.Bad);
        }
        if (_town.Arrivals.Group.Count > 0)
        {
            _lines.AddChild(Widgets.Text($"{Widgets.Count(_town.Arrivals.Group.Count, "newcomer")} waiting at the trade counter", Widgets.SmallFontSize, Widgets.Good));
        }
        _lines.AddChild(new HSeparator());
        if (_progression.CurrentStage is not Stage stage)
        {
            _lines.AddChild(Widgets.Paragraph(Progression.FinishedText, Widgets.SmallFontSize, Widgets.Good));
            return;
        }
        _lines.Row([new HBoxContainer().Row(Widgets.Heading(stage.Name).Expand(), Widgets.KeyCap(KeyNames.Get("toggle_progress"))), .. GoalLines.CreateLeft(_progression)]);
    }

    /// <summary>The time, how many people live in the town, and how many of them have no job.</summary>
    private HBoxContainer CreateSummary()
    {
        HBoxContainer summary = new HBoxContainer().Row(Widgets.Text($"Day {_timeOfDay.Day}, {_timeOfDay.GetFormattedTime()}").Expand());
        int people = _town.Villagers.Count;
        int jobless = _town.Villagers.All.Count(villager => villager.Worker.Job == Jobs.None);
        if (people > 0)
        {
            summary.Row(Widgets.Symbol(Symbols.People), Widgets.Text($"{people}"));
        }
        return jobless == 0 ? summary : summary.Row(Widgets.Symbol(Symbols.Job, Widgets.Idle), Widgets.Text($"{jobless} jobless", color: Widgets.Idle));
    }

    private void AddWarning(string text, Color color) =>
        _lines.AddChild(new HBoxContainer().Row(Widgets.Symbol(Symbols.Warning, color), Widgets.Text(text, Widgets.SmallFontSize, color)));
}
