using Godot;

namespace VoxelTown;

/// <summary>Shows what the player can do while placing a design, or why it can't go there.</summary>
public partial class PlacingHint : Label
{
    public PlacingHint()
    {
        Theme = GD.Load<Theme>("res://ui/theme/game_theme.tres");
        MouseFilter = MouseFilterEnum.Ignore;
        HorizontalAlignment = HorizontalAlignment.Center;
        AddThemeColorOverride("font_shadow_color", Colors.Black);
        SetAnchorsAndOffsetsPreset(LayoutPreset.CenterBottom);
        GrowHorizontal = GrowDirection.Both;
        OffsetTop = -250.0f;
        OffsetBottom = -220.0f;
    }

    /// <summary>Shows the hint. Null hides it.</summary>
    public void Say(string? hint) => Text = hint ?? "";
}
