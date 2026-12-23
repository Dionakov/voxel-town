using System;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>How the town is doing and what to do next, in the corner of the screen.</summary>
public partial class GoalsPanel : PanelContainer
{
    private const double RefreshSeconds = 0.5;
    private const float Width = 330.0f;
    private const string FinishedText = "You reached the end of this version. The town is yours!";

    private readonly Progression _progression;
    private readonly Func<Town> _findTown;
    private readonly TimeOfDay _timeOfDay;
    private readonly VBoxContainer _lines = new();
    private double _secondsToRefresh;

    /// <param name="findTown">The one the player is in.</param>
    public GoalsPanel(Progression progression, Func<Town> findTown, TimeOfDay timeOfDay)
    {
        _progression = progression;
        _findTown = findTown;
        _timeOfDay = timeOfDay;
        Theme = GD.Load<Theme>("res://ui/theme/game_theme.tres");
        MouseFilter = MouseFilterEnum.Ignore;
        SelfModulate = new Color(1.0f, 1.0f, 1.0f, 0.8f);
        CustomMinimumSize = new Vector2(Width, 0.0f);
        SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight, margin: 12);
        GrowHorizontal = GrowDirection.Begin;
        AddChild(new VBoxContainer().Row(_lines, new HSeparator(), CreateKeys()));
    }

    private static Control CreateKeys() => new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }.Row(
        Widgets.KeyCap(KeyNames.Get("toggle_inventory")), Widgets.Text("Bag", Widgets.SmallFontSize, Widgets.Muted),
        Widgets.KeyCap(KeyNames.Get("toggle_town")), Widgets.Text("Town", Widgets.SmallFontSize, Widgets.Muted),
        Widgets.KeyCap(KeyNames.Get("toggle_designs")), Widgets.Text("Designs", Widgets.SmallFontSize, Widgets.Muted),
        Widgets.KeyCap(KeyNames.Get("toggle_map")), Widgets.Text("Map", Widgets.SmallFontSize, Widgets.Muted),
        Widgets.KeyCap(KeyNames.Get("toggle_keys")), Widgets.Text("Keys", Widgets.SmallFontSize, Widgets.Muted));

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
        Town town = _findTown();
        _lines.Clear();
        _lines.Row(
            new HBoxContainer().Row(
                Widgets.Text(Widgets.FormatToxels(town.Trade.Toxels)).Expand(),
                Widgets.Text($"Day {_timeOfDay.Day}, {_timeOfDay.GetFormattedTime()}", Widgets.SmallFontSize, Widgets.Muted)));
        if (town.Villagers.Count > 0)
        {
            int jobless = town.Villagers.All.Count(villager => villager.Worker.Job == Jobs.None);
            _lines.AddChild(new HBoxContainer().Row(
                Widgets.Text($"{town.Name}: {Widgets.Count(town.Villagers.Count, "villager")}", Widgets.SmallFontSize).Expand(),
                Widgets.Text(jobless == 0 ? "" : $"{jobless} without a job", Widgets.SmallFontSize, Widgets.Bad)));
        }
        if (town.Arrivals.Group.Count > 0)
        {
            _lines.AddChild(Widgets.Text($"{town.Arrivals.Group.Count} people ask to join, at the trade counter", Widgets.SmallFontSize, Widgets.Good));
        }
        _lines.AddChild(new HSeparator());
        if (_progression.CurrentStage is not Stage stage)
        {
            _lines.AddChild(Widgets.Paragraph(FinishedText, Widgets.SmallFontSize, Widgets.Good));
            return;
        }
        _lines.AddChild(Widgets.Text(stage.Name));
        foreach ((Goal goal, int index) in stage.Goals.Select((goal, index) => (goal, index)))
        {
            bool isMet = _progression.IsMet(index);
            string progress = goal.Count > 1 && !isMet ? $"{_progression.CountFor(goal)}/{goal.Count}" : "";
            _lines.AddChild(Widgets.CheckLine(goal.Text, isMet, progress));
        }
    }
}
