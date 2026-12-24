using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Draws one bar for each value, side by side. Pointing at a bar with the mouse shows its value.</summary>
public partial class BarChart : Control
{
    private const float MaxBarWidth = 24.0f;
    private const float Gap = 2.0f;
    private const int CornerRadius = 4;
    /// <summary>The space on the left of the bars, for the numbers.</summary>
    private const float NumbersWidth = 56.0f;
    /// <summary>The space above and below the bars, for the texts.</summary>
    private const float TextHeight = 24.0f;
    private static readonly Color BarColor = new(0.224f, 0.529f, 0.898f);
    private static readonly Color HoveredColor = new(0.42f, 0.67f, 0.96f);
    private static readonly Color LineColor = new(0.32f, 0.34f, 0.4f);

    // This style is never released, because Godot can crash when the garbage collector releases one of its resources.
    private static readonly StyleBoxFlat Bar = CreateBar(BarColor);
    private static readonly StyleBoxFlat HoveredBar = CreateBar(HoveredColor);

    private IReadOnlyList<int> _values = [];
    private Func<int, string> _describe = _ => "";
    private string _firstText = "";
    private string _lastText = "";
    private int? _hovered;

    private Font Font => GetThemeDefaultFont();
    private float SlotWidth => Math.Min((Size.X - NumbersWidth) / Math.Max(_values.Count, 1), MaxBarWidth + Gap);
    private float Bottom => Size.Y - TextHeight;

    public BarChart()
    {
        CustomMinimumSize = new Vector2(300.0f, 200.0f);
        MouseExited += () => Hover(null);
    }

    /// <param name="describe">Returns the text to show for the bar at that index.</param>
    /// <param name="firstText">The text below the first bar.</param>
    /// <param name="lastText">The text below the last bar. It is left out if there isn't enough space for both.</param>
    public void Show(IReadOnlyList<int> values, Func<int, string> describe, string firstText, string lastText)
    {
        (_values, _describe, _firstText, _lastText) = (values, describe, firstText, lastText);
        QueueRedraw();
    }

    /// <summary>The next number in the series 1, 2, 5, 10, 20, 50 and so on.</summary>
    public static int RoundUp(int value)
    {
        int power = 1;
        while (10L * power <= value)
        {
            power *= 10;
        }
        return new[] { 1, 2, 5, 10 }.Select(step => step * power).First(rounded => rounded >= value);
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseMotion motion)
        {
            Hover(FindBar(motion.Position));
        }
    }

    public override string _GetTooltip(Vector2 atPosition) => FindBar(atPosition) is int index ? _describe(index) : "";

    public override void _Draw()
    {
        if (_values.Count == 0)
            return;
        int top = RoundUp(Math.Max(_values.Max(), 2));
        foreach (int number in new[] { 0, top / 2, top })
        {
            float y = GetY(number, top);
            DrawLine(new Vector2(NumbersWidth, y), new Vector2(Size.X, y), LineColor);
            DrawText(Widgets.Format(number), new Vector2(0.0f, y + 5.0f), NumbersWidth - 8.0f, HorizontalAlignment.Right);
        }
        for (int index = 0; index < _values.Count; index++)
        {
            DrawBar(index, top);
        }
        DrawText(_firstText, new Vector2(NumbersWidth, Size.Y - 4.0f));
        float lastEnd = NumbersWidth + _values.Count * SlotWidth;
        float lastWidth = Measure(_lastText);
        if (lastEnd - lastWidth > NumbersWidth + Measure(_firstText) + Gap)
        {
            DrawText(_lastText, new Vector2(lastEnd - lastWidth, Size.Y - 4.0f));
        }
    }

    private void DrawBar(int index, int top)
    {
        if (_values[index] <= 0)
            return;
        float y = GetY(_values[index], top);
        StyleBoxFlat bar = index == _hovered ? HoveredBar : Bar;
        DrawStyleBox(bar, new Rect2(NumbersWidth + index * SlotWidth, y, Math.Max(SlotWidth - Gap, 1.0f), Bottom - y));
    }

    private void DrawText(string text, Vector2 position, float width = -1.0f, HorizontalAlignment alignment = HorizontalAlignment.Left) =>
        DrawString(Font, position, text, alignment, width, Widgets.SmallFontSize, Widgets.Muted);

    private float Measure(string text) => Font.GetStringSize(text, fontSize: Widgets.SmallFontSize).X;

    private float GetY(int value, int top) => Bottom - (Bottom - TextHeight) * value / top;

    private void Hover(int? index)
    {
        if (index == _hovered)
            return;
        _hovered = index;
        QueueRedraw();
    }

    /// <summary>The bar under the mouse. The whole height of the chart counts, so that small bars are easy to point at.</summary>
    private int? FindBar(Vector2 position)
    {
        int index = Mathf.FloorToInt((position.X - NumbersWidth) / SlotWidth);
        return index >= 0 && index < _values.Count ? index : null;
    }

    private static StyleBoxFlat CreateBar(Color color) => new() { BgColor = color, CornerRadiusTopLeft = CornerRadius, CornerRadiusTopRight = CornerRadius };
}
