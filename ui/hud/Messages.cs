using Godot;

namespace VoxelTown;

/// <summary>Shows short messages above the hotbar, with the newest at the bottom.</summary>
public partial class Messages : VBoxContainer
{
    private const int MaxLines = 4;
    private const double SecondsShown = 5.0;
    private const float BottomMargin = 105.0f;

    private readonly Feed<string> _feed = new(MaxLines, SecondsShown);
    private int _shownRevision;

    public Messages()
    {
        Theme = GD.Load<Theme>("res://ui/theme/game_theme.tres");
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.CenterBottom);
        GrowHorizontal = GrowDirection.Both;
        GrowVertical = GrowDirection.Begin;
        OffsetTop = -BottomMargin;
        OffsetBottom = -BottomMargin;
        AddThemeConstantOverride("separation", 2);
    }

    public void Say(string text) => _feed.Add(text);

    public override void _Process(double delta)
    {
        _feed.Tick(delta);
        if (_feed.Revision == _shownRevision)
            return;
        _shownRevision = _feed.Revision;
        this.Clear();
        foreach (Feed<string>.Entry entry in _feed.Entries)
        {
            AddChild(Widgets.Note(Widgets.Text(entry.Subject)));
        }
    }
}
