using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows how the villagers with a job spend their time, as a bar in three colors and as text.</summary>
public partial class TimeUseBar : VBoxContainer
{
    /// <summary>The bar is hidden until this much time was measured, because it would not mean much.</summary>
    private const double MinSeconds = 60.0;
    private const float Height = 8.0f;

    private static readonly IReadOnlyList<(Activity Activity, string Name, Color Color)> Parts =
    [
        (Activity.AtWork, "at work", Widgets.Good),
        (Activity.OnTheWay, "on the way", Widgets.Idle),
        (Activity.Waiting, "waiting", new Color(0.42f, 0.44f, 0.5f)),
    ];

    private readonly IReadOnlyList<ColorRect> _rects = Parts.Select(part => new ColorRect { Color = part.Color, CustomMinimumSize = new Vector2(0.0f, Height) }.Expand()).ToList();
    private readonly Label _text = Widgets.Text("", Widgets.SmallFontSize, Widgets.Muted);

    public TimeUseBar()
    {
        HBoxContainer bar = new();
        bar.AddThemeConstantOverride("separation", 0);
        foreach (ColorRect rect in _rects)
        {
            bar.AddChild(rect);
        }
        AddThemeConstantOverride("separation", 2);
        AddChild(bar);
        AddChild(_text);
        Visible = false;
    }

    public void Update(TimeUse use)
    {
        Visible = use.Total >= MinSeconds;
        foreach ((ColorRect rect, (Activity activity, _, _)) in _rects.Zip(Parts))
        {
            rect.SizeFlagsStretchRatio = (float)use.GetShare(activity);
            rect.Visible = use.GetShare(activity) > 0.0;
        }
        _text.Text = string.Join(",  ", Parts.Select(part => $"{use.GetShare(part.Activity) * 100.0:0}% {part.Name}"));
    }
}
