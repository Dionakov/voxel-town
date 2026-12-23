using System;
using Godot;

namespace VoxelTown;

/// <summary>Small pieces shared by the screens that are built in code.</summary>
public static class Widgets
{
    public const int SmallFontSize = 14;
    public const int TitleFontSize = 26;
    private const float MenuButtonHeight = 40.0f;
    private const float SliderWidth = 180.0f;
    public static readonly Color Muted = new(0.72f, 0.74f, 0.78f);
    public static readonly Color Good = new(0.55f, 0.85f, 0.5f);
    public static readonly Color Bad = new(0.95f, 0.55f, 0.45f);

    public static Label Text(string text = "", int fontSize = 0, Color? color = null)
    {
        Label label = new() { Text = text, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        if (fontSize > 0)
        {
            label.AddThemeFontSizeOverride("font_size", fontSize);
        }
        if (color != null)
        {
            label.AddThemeColorOverride("font_color", color.Value);
        }
        return label;
    }

    public static Button Button(string text, Action onPressed)
    {
        Button button = new() { Text = text, FocusMode = Control.FocusModeEnum.None, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        button.Pressed += onPressed;
        return button;
    }

    /// <summary>One of a column of buttons.</summary>
    public static Button MenuButton(string text, Action onPressed)
    {
        Button button = Button(text, onPressed);
        button.CustomMinimumSize = new Vector2(0.0f, MenuButtonHeight);
        return button;
    }

    /// <summary>A key of the keyboard, to press.</summary>
    public static PanelContainer KeyCap(string key)
    {
        Label label = Text(key, SmallFontSize);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        PanelContainer cap = new() { ThemeTypeVariation = "KeyCap", SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        cap.AddChild(label);
        return cap;
    }

    public static HSlider Slider(NumberRange range, double value, Action<double> onChanged)
    {
        HSlider slider = new()
        {
            MinValue = range.Min,
            MaxValue = range.Max,
            Step = range.Step,
            Value = value,
            FocusMode = Control.FocusModeEnum.None,
            CustomMinimumSize = new Vector2(SliderWidth, 0.0f),
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        slider.ValueChanged += newValue => onChanged(newValue);
        return slider;
    }

    public static TextureRect Icon(Texture2D? texture, int size) => new()
    {
        Texture = texture,
        CustomMinimumSize = new Vector2(size, size),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
    };

    /// <summary>Takes the width it gets, and scrolls when the content is too tall.</summary>
    public static ScrollContainer Scroll(Control content)
    {
        ScrollContainer scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        scroll.AddChild(content.Expand());
        return scroll.Expand();
    }

    /// <summary>Children one after another, with a few pixels between them.</summary>
    public static T Row<T>(this T container, params Control[] children) where T : BoxContainer
    {
        container.AddThemeConstantOverride("separation", 8);
        foreach (Control child in children)
        {
            container.AddChild(child);
        }
        return container;
    }

    public static T Expand<T>(this T control) where T : Control
    {
        control.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        return control;
    }

    public static void Clear(this Control container)
    {
        foreach (Node child in container.GetChildren())
        {
            container.RemoveChild(child);
            child.QueueFree();
        }
    }
}
