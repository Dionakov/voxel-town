using Godot;

namespace VoxelTown;

/// <summary>How full a need is, from 0 to 100. Red once it slows the villager.</summary>
public partial class NeedBar : VBoxContainer
{
    private const float Height = 8.0f;

    private readonly Label _name;
    private readonly ProgressBar _bar;

    public NeedBar(string name, float width)
    {
        _name = Widgets.Text(name, Widgets.SmallFontSize, Widgets.Muted);
        _bar = new ProgressBar
        {
            MaxValue = Needs.Max,
            ShowPercentage = false,
            CustomMinimumSize = new Vector2(width, Height),
        };
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        AddThemeConstantOverride("separation", 2);
        AddChild(_name);
        AddChild(_bar);
    }

    public void Update(double level)
    {
        Color color = level < Needs.SlowLevel ? Widgets.Bad : Widgets.Muted;
        _name.AddThemeColorOverride("font_color", color);
        _bar.Modulate = level < Needs.SlowLevel ? Widgets.Bad : Colors.White;
        _bar.Value = level;
    }
}
