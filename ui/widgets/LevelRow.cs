using Godot;

namespace VoxelTown;

/// <summary>A line with the symbol and the name of a need, its level as a bar, and its level as a text.</summary>
public partial class LevelRow : HBoxContainer
{
    private const float NameWidth = 74.0f;
    private const float TextWidth = 74.0f;

    private readonly TextureRect _symbol;
    private readonly SegmentBar _bar;
    private readonly Label _text = Widgets.Text(fontSize: Widgets.SmallFontSize);

    public LevelRow(Texture2D symbol, string name, int segments = 10)
    {
        _symbol = Widgets.Symbol(symbol);
        _bar = new SegmentBar(segments).Expand();
        Label title = Widgets.Text(name, Widgets.SmallFontSize);
        title.CustomMinimumSize = new Vector2(NameWidth, 0.0f);
        _text.CustomMinimumSize = new Vector2(TextWidth, 0.0f);
        _text.HorizontalAlignment = HorizontalAlignment.Right;
        this.Row(_symbol, title, _bar, _text);
    }

    /// <param name="share">From 0 to 1.</param>
    public void Update(double share, LevelText text)
    {
        _bar.Update(share, text.Color);
        _text.Text = text.Text;
        _text.AddThemeColorOverride("font_color", text.Color ?? Colors.White);
        _symbol.Modulate = text.Color ?? Colors.White;
    }
}
