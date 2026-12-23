using Godot;

namespace VoxelTown;

/// <summary>One short line at a time, above the hotbar.</summary>
public partial class Messages : Label
{
    private const double SecondsShown = 4.0;

    private double _secondsLeft;

    public Messages()
    {
        Theme = GD.Load<Theme>("res://ui/theme/game_theme.tres");
        MouseFilter = MouseFilterEnum.Ignore;
        HorizontalAlignment = HorizontalAlignment.Center;
        AddThemeColorOverride("font_shadow_color", Colors.Black);
        SetAnchorsAndOffsetsPreset(LayoutPreset.CenterBottom);
        GrowHorizontal = GrowDirection.Both;
        OffsetTop = -130.0f;
        OffsetBottom = -100.0f;
    }

    public void Say(string text)
    {
        Text = text;
        _secondsLeft = SecondsShown;
    }

    public override void _Process(double delta)
    {
        _secondsLeft -= delta;
        Visible = _secondsLeft > 0.0;
    }
}
