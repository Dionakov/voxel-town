using System;
using Godot;

namespace VoxelTown;

/// <summary>
/// A screen with a title and a single panel, in the middle or at the right side. It is built in code, and its content is
/// refreshed while it is open.
/// </summary>
public abstract partial class PanelScreen : GameScreen
{
    private const double RefreshSeconds = 0.5;
    private static readonly Color BackdropColor = new(0.0f, 0.0f, 0.0f, 0.35f);

    /// <summary>The space between the window and a panel at the side.</summary>
    private const float SideMargin = 20.0f;

    private readonly Label _title = Widgets.Title();
    private readonly MarginContainer _body = new() { ThemeTypeVariation = "ScreenBody", SizeFlagsVertical = SizeFlags.ExpandFill };
    private double _secondsToRefresh;

    /// <summary>The title, and what a screen adds below it.</summary>
    protected VBoxContainer Titles { get; } = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter }.Expand();

    /// <summary>The strip with the title. What a screen adds to it comes before the close button.</summary>
    protected HBoxContainer Header { get; } = new HBoxContainer().Row();

    /// <summary>The content of the panel, below the title.</summary>
    protected VBoxContainer Content { get; } = new() { SizeFlagsVertical = SizeFlags.ExpandFill };

    protected string Title
    {
        set => _title.Text = value;
    }

    /// <param name="hasCloseButton">False for a menu that has its own button to close it.</param>
    /// <param name="isAtSide">True to show the panel at the right side and keep the world visible beside it.</param>
    protected PanelScreen(Vector2 minimumSize, bool hasCloseButton = true, bool isAtSide = false)
    {
        Hide();
        SetAnchorsPreset(LayoutPreset.FullRect);
        // Stop the clicks and wheel turns that no button uses. Otherwise, the camera would receive them and capture the mouse.
        MouseFilter = MouseFilterEnum.Stop;
        MouseForcePassScrollEvents = false;
        Theme = GD.Load<Theme>("res://ui/theme/game_theme.tres");
        Content.AddThemeConstantOverride("separation", 8);

        ColorRect backdrop = new() { Color = BackdropColor, Visible = !isAtSide };
        backdrop.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(backdrop);

        CenterContainer center = new() { MouseFilter = MouseFilterEnum.Ignore };
        PanelContainer panel = new() { ThemeTypeVariation = "ScreenPanel", CustomMinimumSize = minimumSize };
        PanelContainer header = new() { ThemeTypeVariation = "ScreenHeader" };
        VBoxContainer parts = new();
        parts.AddThemeConstantOverride("separation", 0);
        Titles.AddThemeConstantOverride("separation", 0);
        Titles.AddChild(_title);
        Header.AddChild(Titles);
        header.AddChild(new HBoxContainer().Row([Header.Expand(), .. hasCloseButton ? [Widgets.SymbolButton(Symbols.Close, "Close", Close)] : Array.Empty<Control>()]));
        _body.AddChild(Content);
        parts.AddChild(header);
        parts.AddChild(_body);
        panel.AddChild(parts);
        center.AddChild(panel);
        AddChild(center);
        Resized += FitPanel;
        center.MinimumSizeChanged += FitPanel;

        void FitPanel() => Fit(center, isAtSide);
    }

    /// <summary>Lets the content touch the edges of the panel, for example a row of tabs.</summary>
    protected void RemoveMargins() => _body.ThemeTypeVariation = "";

    /// <summary>Makes the panel smaller if it doesn't fit, for example in a small window or with large texts.</summary>
    private void Fit(Control center, bool isAtSide)
    {
        Vector2 needed = center.GetCombinedMinimumSize();
        float scale = Mathf.Min(1.0f, Mathf.Min(Size.X / needed.X, Size.Y / needed.Y));
        float width = isAtSide ? Mathf.Min(needed.X * scale + 2.0f * SideMargin, Size.X) : Size.X;
        center.Scale = scale * Vector2.One;
        center.Position = new Vector2(Size.X - width, 0.0f);
        center.Size = new Vector2(width, Size.Y) / scale;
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
