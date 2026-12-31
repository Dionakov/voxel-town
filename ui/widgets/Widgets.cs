using System;
using System.Globalization;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Small building blocks for the screens, which are built in code.</summary>
public static class Widgets
{
    public const int SmallFontSize = 14;
    private const int ScrollBarGap = 10;
    private const int SymbolSize = 18;
    private const float MenuButtonHeight = 40.0f;
    private const float SliderWidth = 180.0f;
    /// <summary>The color of what the player can act on, and of what is selected.</summary>
    public static readonly Color Accent = new(0.961f, 0.569f, 0.165f);
    public static readonly Color Muted = new(0.702f, 0.725f, 0.741f);
    public static readonly Color Good = new(0.66f, 0.82f, 0.56f);
    public static readonly Color Bad = new(1.0f, 0.518f, 0.443f);
    /// <summary>The color for something that deserves attention but isn't a problem.</summary>
    public static readonly Color Idle = new(1.0f, 0.827f, 0.306f);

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

    /// <summary>A text that can take several lines, as wide as its container.</summary>
    public static Label Paragraph(string text, int fontSize = 0, Color? color = null)
    {
        Label label = Text(text, fontSize, color);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        return label.Expand();
    }

    /// <summary>The name of a screen.</summary>
    public static Label Title(string text = "")
    {
        Label label = Text(text);
        label.ThemeTypeVariation = "Title";
        return label;
    }

    /// <summary>The name of a part of a screen.</summary>
    public static Label Heading(string text = "")
    {
        Label label = Text(text);
        label.ThemeTypeVariation = "Heading";
        return label;
    }

    /// <summary>A line with a checkbox and a text. The box is filled if the line is done.</summary>
    /// <param name="progress">A text on the right, such as "2/3".</param>
    public static HBoxContainer CheckLine(string text, bool isDone, string progress = "") => new HBoxContainer().Row(
        Symbol(isDone ? Symbols.Done : Symbols.ToDo, isDone ? Good : Muted),
        Paragraph(text, SmallFontSize, isDone ? Good : null),
        Text(progress, SmallFontSize, Muted));

    /// <summary>A number with its noun, such as "1 villager" or "2 villagers".</summary>
    public static string Count(int count, string noun) => count == 1 ? $"1 {noun}" : $"{Format(count)} {noun}s";

    /// <summary>Writes whole meters, such as "850 m", then kilometers, such as "3.4 km".</summary>
    public static string FormatDistance(double meters)
    {
        if (meters >= 999.5)
        {
            double kilometers = meters / 1000;
            return kilometers.ToString("F1", CultureInfo.InvariantCulture) + " km";
        }

        return meters.ToString("F0", CultureInfo.InvariantCulture) + " m";
    }

    /// <summary>
    /// Writes a number such as "1,000". It ignores the language of the computer, because the game is in English.
    /// </summary>
    public static string Format(int number) => number.ToString("N0", CultureInfo.InvariantCulture);

    /// <summary>A text drawn directly over the game, with an outline that keeps it readable on any background.</summary>
    public static Label Caption(string text, Color? color = null)
    {
        Label label = Text(text, color: color);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.AddThemeColorOverride("font_outline_color", new Color(0.0f, 0.0f, 0.0f, 0.8f));
        label.AddThemeConstantOverride("outline_size", 6);
        return label;
    }

    /// <summary>A dark strip around something that is shown over the world, so that it can be read in front of anything.</summary>
    public static PanelContainer Note(Control content)
    {
        PanelContainer note = new() { ThemeTypeVariation = "Note", MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        note.AddChild(content);
        return note;
    }

    /// <summary>The keys of these actions, one beside the other.</summary>
    public static HBoxContainer KeyCaps(params string[] actions)
    {
        HBoxContainer keys = new HBoxContainer().Row([.. actions.Select(action => KeyCap(KeyNames.Get(action)))]);
        keys.AddThemeConstantOverride("separation", 3);
        return keys;
    }

    public static Button Button(string text, Action onPressed)
    {
        Button button = new() { Text = text, FocusMode = Control.FocusModeEnum.None, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        button.Pressed += onPressed;
        return button;
    }

    /// <summary>The button for what the player most likely wants to do. Use at most one per question or problem.</summary>
    public static Button MainButton(string text, Action onPressed)
    {
        Button button = Button(text, onPressed);
        button.ThemeTypeVariation = "MainButton";
        return button;
    }

    /// <summary>A button with only a picture. Use it only for a symbol that everybody knows.</summary>
    public static Button SymbolButton(Texture2D symbol, string tooltip, Action onPressed)
    {
        Button button = Button("", onPressed).WithSymbol(symbol);
        button.TooltipText = tooltip;
        return button;
    }

    /// <summary>The name of a column of a table. A column without a width takes the space that is left.</summary>
    /// <param name="hint">Explains the column when the mouse is on the name.</param>
    public static Label ColumnHeading(string text, float width = 0.0f, HorizontalAlignment alignment = HorizontalAlignment.Left, string hint = "")
    {
        Label label = Text(text, SmallFontSize, Muted);
        label.CustomMinimumSize = new Vector2(width, 0.0f);
        label.HorizontalAlignment = alignment;
        label.TooltipText = hint;
        label.MouseFilter = Control.MouseFilterEnum.Pass;
        return label;
    }

    /// <summary>Puts a symbol before the text of a button.</summary>
    public static Button WithSymbol(this Button button, Texture2D symbol)
    {
        button.Icon = symbol;
        button.AddThemeConstantOverride("icon_max_width", SymbolSize);
        return button;
    }

    /// <summary>A button for a vertical menu.</summary>
    public static Button MenuButton(string text, Action onPressed)
    {
        Button button = Button(text, onPressed);
        button.CustomMinimumSize = new Vector2(0.0f, MenuButtonHeight);
        return button;
    }

    /// <summary>A field for a short text.</summary>
    /// <param name="onChanged">Gets the text each time that the player changes it.</param>
    public static LineEdit Field(int maxLength, Action<string> onChanged)
    {
        LineEdit field = new() { MaxLength = maxLength, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        field.TextChanged += text => onChanged(text);
        return field.Expand();
    }

    /// <summary>The picture of a keyboard key.</summary>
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

    /// <param name="symbol">One of Symbols.</param>
    public static TextureRect Symbol(Texture2D symbol, Color? color = null, int size = SymbolSize)
    {
        TextureRect icon = Icon(symbol, size);
        icon.Modulate = color ?? Colors.White;
        icon.MouseFilter = Control.MouseFilterEnum.Ignore;
        return icon;
    }

    /// <summary>A container that takes the available width and scrolls if its content is too tall.</summary>
    public static ScrollContainer Scroll(Control content)
    {
        ScrollContainer scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        MarginContainer margin = new();
        margin.AddThemeConstantOverride("margin_right", ScrollBarGap);
        margin.AddChild(content);
        scroll.AddChild(margin.Expand());
        return scroll.Expand();
    }

    /// <summary>Adds the children to the container with a few pixels between them, and returns the container.</summary>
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
