using System;
using Godot;

namespace VoxelTown;

/// <summary>A screen that is one panel in the middle, with a title. Built in code, and refreshed while it's open.</summary>
public abstract partial class PanelScreen : GameScreen
{
    private const double RefreshSeconds = 0.5;
    private static readonly Color BackdropColor = new(0.0f, 0.0f, 0.0f, 0.35f);

    private readonly Label _title = Widgets.Text(fontSize: Widgets.TitleFontSize).Expand();
    private double _secondsToRefresh;

    /// <summary>Under the title.</summary>
    protected VBoxContainer Content { get; } = new() { SizeFlagsVertical = SizeFlags.ExpandFill };

    protected string Title
    {
        set => _title.Text = value;
    }

    /// <param name="hasCloseButton">Off for a menu with a button of its own for it.</param>
    /// <param name="widthShare">The panel is in the middle of this part of the window, from the left. Below 1, the world shows beside it.</param>
    protected PanelScreen(Vector2 minimumSize, bool hasCloseButton = true, float widthShare = 1.0f)
    {
        Hide();
        SetAnchorsPreset(LayoutPreset.FullRect);
        // Clicks and wheel turns that nothing else takes stop here: the camera would capture the mouse for the game.
        MouseFilter = MouseFilterEnum.Stop;
        MouseForcePassScrollEvents = false;
        Theme = GD.Load<Theme>("res://ui/theme/game_theme.tres");
        Content.AddThemeConstantOverride("separation", 8);

        ColorRect backdrop = new() { Color = BackdropColor };
        backdrop.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(backdrop);

        CenterContainer center = new() { MouseFilter = MouseFilterEnum.Ignore };
        PanelContainer panel = new() { CustomMinimumSize = minimumSize };
        panel.AddChild(new VBoxContainer().Row(
            new HBoxContainer().Row([_title, .. hasCloseButton ? [Widgets.Button("Close", Close)] : Array.Empty<Control>()]),
            Content));
        center.AddChild(panel);
        AddChild(center);
        Resized += FitPanel;
        center.MinimumSizeChanged += FitPanel;

        void FitPanel() => Fit(center, new Vector2(Size.X * widthShare, Size.Y));
    }

    /// <summary>Shrinks a panel that is larger than its room, which a small window or large texts can cause.</summary>
    private static void Fit(Control center, Vector2 room)
    {
        Vector2 needed = center.GetCombinedMinimumSize();
        float scale = Mathf.Min(1.0f, Mathf.Min(room.X / needed.X, room.Y / needed.Y));
        center.Scale = scale * Vector2.One;
        center.Size = room / scale;
    }

    /// <summary>Twice a second. Nothing to do for a screen that never changes.</summary>
    protected virtual void Refresh() { }

    protected override void OnOpened() => _secondsToRefresh = 0.0;

    public override void _Process(double delta)
    {
        _secondsToRefresh -= delta;
        // A button that is replaced between press and release would lose the click.
        if (!Visible || _secondsToRefresh > 0.0 || Input.IsMouseButtonPressed(MouseButton.Left))
            return;
        _secondsToRefresh = RefreshSeconds;
        Refresh();
    }

    /// <summary>For a change that the player must see at once.</summary>
    protected void RefreshSoon() => _secondsToRefresh = 0.0;
}
