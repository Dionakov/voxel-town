using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows how the villagers with a job spend their time, as a bar in three grays and as text.</summary>
public partial class TimeUseBar : VBoxContainer
{
    /// <summary>The bar is hidden until this much time was measured, because it would not mean much.</summary>
    private const double MinSeconds = 60.0;
    private const float Height = 8.0f;

    private static readonly IReadOnlyList<(Activity Activity, string Name, Color Color)> Parts =
    [
        (Activity.AtWork, "Working", new Color(0.914f, 0.925f, 0.925f)),
        (Activity.OnTheWay, "Walking", new Color(0.553f, 0.592f, 0.62f)),
        (Activity.Waiting, "Waiting", new Color(0.298f, 0.329f, 0.353f)),
    ];

    private readonly IReadOnlyList<ColorRect> _rects = Parts.Select(part => new ColorRect { Color = part.Color, CustomMinimumSize = new Vector2(0.0f, Height) }.Expand()).ToList();
    private readonly IReadOnlyList<Label> _texts = Parts.Select(_ => Widgets.Text("", Widgets.SmallFontSize, Widgets.Muted)).ToList();

    /// <param name="hasTexts">False to show the shares only as a tooltip.</param>
    public TimeUseBar(bool hasTexts = true)
    {
        HBoxContainer bar = new();
        bar.AddThemeConstantOverride("separation", 0);
        foreach (ColorRect rect in _rects)
        {
            bar.AddChild(rect);
        }
        AddThemeConstantOverride("separation", 2);
        AddChild(bar);
        HBoxContainer texts = new HBoxContainer().Row(_texts[0].Expand(), _texts[1], _texts[2].Expand());
        texts.Visible = hasTexts;
        AddChild(texts);
        _texts[2].HorizontalAlignment = HorizontalAlignment.Right;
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
        foreach ((Label text, (Activity activity, string name, _)) in _texts.Zip(Parts))
        {
            text.Text = $"{name} {use.GetShare(activity) * 100.0:0}%";
        }
        TooltipText = string.Join('\n', _texts.Select(text => text.Text));
    }
}
