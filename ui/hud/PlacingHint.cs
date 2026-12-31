using Godot;

namespace VoxelTown;

/// <summary>Shows what the player can do while placing a design, or why it can't go there.</summary>
public partial class PlacingHint : PanelContainer
{
    private readonly Label _text = Widgets.Text();

    public PlacingHint()
    {
        Theme = GD.Load<Theme>("res://ui/theme/game_theme.tres");
        MouseFilter = MouseFilterEnum.Ignore;
        ThemeTypeVariation = "Note";
        _text.HorizontalAlignment = HorizontalAlignment.Center;
        AddChild(_text);
        Hide();
        SetAnchorsAndOffsetsPreset(LayoutPreset.CenterBottom);
        GrowHorizontal = GrowDirection.Both;
        OffsetTop = -250.0f;
        OffsetBottom = -220.0f;
    }

    /// <summary>Shows the hint. Null hides it.</summary>
    public void Say(string? hint)
    {
        _text.Text = hint ?? "";
        Visible = _text.Text != "";
        // A panel grows with its text but doesn't shrink by itself.
        ResetSize();
    }
}
