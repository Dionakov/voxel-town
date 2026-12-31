using Godot;

namespace VoxelTown;

/// <summary>A bar made of small blocks, to show a level that one compares at a glance, such as a need.</summary>
public partial class SegmentBar : Control
{
    private const float Height = 9.0f;
    private const float Gap = 2.0f;
    private static readonly Color EmptyColor = new(0.098f, 0.106f, 0.114f);
    private static readonly Color FullColor = new(0.914f, 0.925f, 0.925f);

    private readonly int _count;
    private int _filled;
    private Color _color = FullColor;

    /// <param name="count">How many blocks the bar has.</param>
    public SegmentBar(int count, float minimumWidth = 0.0f)
    {
        _count = count;
        CustomMinimumSize = new Vector2(minimumWidth, Height);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <param name="share">From 0 to 1. Anything above 0 fills at least one block.</param>
    /// <param name="color">Only for a level that needs attention.</param>
    public void Update(double share, Color? color = null)
    {
        _filled = Mathf.Clamp(Mathf.Max(Mathf.RoundToInt(share * _count), share > 0.0 ? 1 : 0), 0, _count);
        _color = color ?? FullColor;
        QueueRedraw();
    }

    public override void _Draw()
    {
        float width = (Size.X + Gap) / _count;
        for (int index = 0; index < _count; index++)
        {
            DrawRect(new Rect2(index * width, 0.0f, width - Gap, Size.Y), index < _filled ? _color : EmptyColor);
        }
    }
}
