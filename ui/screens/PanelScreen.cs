using Godot;

namespace VoxelTown;

/// <summary>A screen that is one panel in the middle, with a title. Built in code, and refreshed while it's open.</summary>
public abstract partial class PanelScreen : GameScreen
{
    private const double RefreshSeconds = 0.5;

    private readonly Label _title = Widgets.Text(fontSize: Widgets.TitleFontSize).Expand();
    private double _secondsToRefresh;

    /// <summary>Under the title.</summary>
    protected VBoxContainer Content { get; } = new() { SizeFlagsVertical = SizeFlags.ExpandFill };

    protected string Title
    {
        set => _title.Text = value;
    }

    protected PanelScreen(Vector2 minimumSize)
    {
        Hide();
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        Theme = GD.Load<Theme>("res://ui/theme/game_theme.tres");
        Content.AddThemeConstantOverride("separation", 8);

        CenterContainer center = new() { MouseFilter = MouseFilterEnum.Ignore };
        center.SetAnchorsPreset(LayoutPreset.FullRect);
        PanelContainer panel = new() { CustomMinimumSize = minimumSize };
        panel.AddChild(new VBoxContainer().Row(
            new HBoxContainer().Row(_title, Widgets.Button("Close", Close)),
            Content));
        center.AddChild(panel);
        AddChild(center);
    }

    protected abstract void Refresh();

    protected override void OnOpened() => _secondsToRefresh = 0.0;

    public override void _Process(double delta)
    {
        _secondsToRefresh -= delta;
        if (!Visible || _secondsToRefresh > 0.0)
            return;
        _secondsToRefresh = RefreshSeconds;
        Refresh();
    }

    /// <summary>For a change that the player must see at once.</summary>
    protected void RefreshSoon() => _secondsToRefresh = 0.0;
}
