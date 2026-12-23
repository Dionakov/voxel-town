using System;
using Godot;

namespace VoxelTown;

/// <summary>Small pieces shared by the screens that are built in code.</summary>
public static class Widgets
{
    public const int SmallFontSize = 14;
    public const int TitleFontSize = 26;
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
