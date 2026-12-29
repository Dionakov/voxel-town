using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows the state of the town and the goals that are left in this stage, in the corner of the screen.</summary>
public partial class GoalsPanel : PanelContainer
{
    private const double RefreshSeconds = 0.5;
    private const float Width = 330.0f;

    private readonly Progression _progression;
    private readonly Town _town;
    private readonly TimeOfDay _timeOfDay;
    private readonly VBoxContainer _lines = new();
    private double _secondsToRefresh;

    public GoalsPanel(Progression progression, Town town, TimeOfDay timeOfDay)
    {
        _progression = progression;
        _town = town;
        _timeOfDay = timeOfDay;
        Theme = GD.Load<Theme>("res://ui/theme/game_theme.tres");
        MouseFilter = MouseFilterEnum.Ignore;
        SelfModulate = new Color(1.0f, 1.0f, 1.0f, 0.55f);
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
        _lines.Clear();
        _lines.Row(
            new HBoxContainer().Row(
                Widgets.Text(Widgets.FormatToxels(_town.Trade.Toxels)).Expand(),
                Widgets.Text($"Day {_timeOfDay.Day}, {_timeOfDay.GetFormattedTime()}", Widgets.SmallFontSize, Widgets.Muted)));
        if (_town.Villagers.Count > 0)
        {
            int jobless = _town.Villagers.All.Count(villager => villager.Worker.Job == Jobs.None);
            _lines.AddChild(new HBoxContainer().Row(
                Widgets.Text(Widgets.Count(_town.Villagers.Count, "villager"), Widgets.SmallFontSize).Expand(),
                Widgets.Text(jobless == 0 ? "" : $"{jobless} without a job", Widgets.SmallFontSize, Widgets.Bad)));
        }
        if (_town.Arrivals.Group.Count > 0)
        {
            _lines.AddChild(Widgets.Text($"{_town.Arrivals.Group.Count} people ask to join, at the trade counter", Widgets.SmallFontSize, Widgets.Good));
        }
        _lines.AddChild(new HSeparator());
        if (_progression.CurrentStage is not Stage stage)
        {
            _lines.AddChild(Widgets.Paragraph(Progression.FinishedText, Widgets.SmallFontSize, Widgets.Good));
            return;
        }
        _lines.Row([new HBoxContainer().Row(Widgets.Text(stage.Name).Expand(), Widgets.KeyCap(KeyNames.Get("toggle_progress"))), .. GoalLines.CreateLeft(_progression)]);
    }
}
