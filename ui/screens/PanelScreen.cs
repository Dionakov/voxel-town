using System;
using Godot;

namespace VoxelTown;

/// <summary>
/// A screen with a single panel in the middle and a title. It is built in code, and its content
/// is refreshed while it is open.
/// </summary>
public abstract partial class PanelScreen : GameScreen
{
    private const double RefreshSeconds = 0.5;
    private static readonly Color BackdropColor = new(0.0f, 0.0f, 0.0f, 0.35f);

    private readonly Label _title = Widgets.Text(fontSize: Widgets.TitleFontSize).Expand();
    private double _secondsToRefresh;

    /// <summary>The content of the panel, below the title.</summary>
    protected VBoxContainer Content { get; } = new() { SizeFlagsVertical = SizeFlags.ExpandFill };

    protected string Title
    {
        set => _title.Text = value;
    }

    /// <param name="hasCloseButton">False for a menu that has its own button to close it.</param>
    /// <param name="widthShare">The share of the window used to center the panel, starting from the left. Below 1, the world stays visible beside the panel.</param>
    protected PanelScreen(Vector2 minimumSize, bool hasCloseButton = true, float widthShare = 1.0f)
    {
        Hide();
        SetAnchorsPreset(LayoutPreset.FullRect);
        // Stop the clicks and wheel turns that no button uses. Otherwise, the camera would receive them and capture the mouse.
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

    /// <summary>Makes the panel smaller if it doesn't fit, for example in a small window or with large texts.</summary>
    private static void Fit(Control center, Vector2 room)
    {
        Vector2 needed = center.GetCombinedMinimumSize();
        float scale = Mathf.Min(1.0f, Mathf.Min(room.X / needed.X, room.Y / needed.Y));
        center.Scale = scale * Vector2.One;
        center.Size = room / scale;
    }

    /// <summary>Updates the content. It is called twice per second. A screen that never changes doesn't need it.</summary>
    protected virtual void Refresh() { }

    protected override void OnOpened() => _secondsToRefresh = 0.0;

    public override void _Process(double delta)
    {
        _secondsToRefresh -= delta;
        // Don't refresh while the mouse button is down: if a button is replaced during a click, the click is lost.
        if (!Visible || _secondsToRefresh > 0.0 || Input.IsMouseButtonPressed(MouseButton.Left))
            return;
        _secondsToRefresh = RefreshSeconds;
        Refresh();
    }

    /// <summary>Refreshes in the next frame, for a change that the player must see at once.</summary>
    protected void RefreshSoon() => _secondsToRefresh = 0.0;
}
