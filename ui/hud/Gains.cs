using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows the items that the player just received, beside the hotbar.</summary>
public partial class Gains : VBoxContainer
{
    private const int MaxLines = 6;
    private const double SecondsShown = 3.0;
    private const int IconSize = 28;
    private const int Margin = 16;

    private readonly Feed<ItemDefinition> _feed = new(MaxLines, SecondsShown);
    private readonly Inventory _inventory;
    private int _shownRevision;

    public Gains(Inventory inventory)
    {
        _inventory = inventory;
        Theme = GD.Load<Theme>("res://ui/theme/game_theme.tres");
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.LeftWide, margin: Margin);
        Alignment = AlignmentMode.End;
        AddThemeConstantOverride("separation", 2);
    }

    public void Show(ItemDefinition item, int count) => _feed.Add(item, count);

    public override void _Process(double delta)
    {
        _feed.Tick(delta);
        if (_feed.Revision == _shownRevision)
            return;
        _shownRevision = _feed.Revision;
        this.Clear();
        this.Row(_feed.Entries.Select(CreateLine).ToArray());
    }

    private Control CreateLine(Feed<ItemDefinition>.Entry entry) => new HBoxContainer().Row(
        Widgets.Icon(entry.Subject.Icon, IconSize),
        Widgets.Caption($"+{entry.Count} {entry.Subject.DisplayName}  ({_inventory.CountOf(entry.Subject)})"));
}
