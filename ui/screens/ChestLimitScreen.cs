using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Lets the player tick the items that villagers bring to a chest, and copy that choice to other chests.</summary>
public partial class ChestLimitScreen : PanelScreen
{
    private const int Columns = 3;
    private const int IconSize = 24;
    private const int MaxSearchLength = 30;

    private readonly Dictionary<ItemDefinition, CheckBox> _boxes;
    private readonly LineEdit _search;
    private readonly Label _summary = Widgets.Paragraph("", Widgets.SmallFontSize, Widgets.Muted);
    private readonly Button _tickContent;
    private readonly Button _paste;
    /// <summary>The choice that the player copied from a chest. Null before the first time.</summary>
    private IReadOnlyList<ItemDefinition>? _copied;
    private Chest _chest = new();

    public ChestLimitScreen(ItemGroups groups) : base(new Vector2(960.0f, 540.0f))
    {
        Title = "What villagers bring here";
        _boxes = groups.All.SelectMany(group => group.Items).OrderBy(item => item.DisplayName).ToDictionary(item => item, CreateBox);
        _search = Widgets.Field(MaxSearchLength, _ => ShowFound());
        _search.PlaceholderText = "Search";
        _tickContent = Widgets.Button("Tick what is in the chest", () => Accept(_chest.AcceptedKinds.Union(_chest.Counts.Keys)));
        _paste = Widgets.Button("Paste", () => Accept(_copied!));
        GridContainer grid = new() { Columns = Columns };
        foreach (CheckBox box in _boxes.Values)
        {
            grid.AddChild(box.Expand());
        }
        ScrollContainer scroll = Widgets.Scroll(grid);
        scroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        Content.Row(
            new HBoxContainer().Row(
                _search,
                Widgets.Button("Copy", () => _copied = _chest.AcceptedKinds),
                _paste,
                _tickContent,
                Widgets.Button("Untick all", () => Accept([]))),
            new HBoxContainer().Row([.. groups.All.Select(group => Widgets.Button(group.Name, () => Toggle(group.Items)))]),
            scroll,
            _summary);
    }

    /// <summary>Chooses the chest to change. Call it before opening the screen.</summary>
    public void Choose(Chest chest)
    {
        _chest = chest;
        _search.Text = "";
        ShowFound();
    }

    protected override void Refresh()
    {
        foreach ((ItemDefinition item, CheckBox box) in _boxes)
        {
            // The icons of blocks are only ready a moment after the game starts, so set the icon at each refresh.
            box.Icon = item.Icon;
            box.SetPressedNoSignal(_chest.AcceptedKinds.Contains(item));
        }
        _paste.Disabled = _copied == null;
        _tickContent.Disabled = _chest.IsEmpty;
        _summary.Text = _chest.AcceptedKinds.Count == 0
            ? "Nothing is ticked, so they bring anything."
            : $"They only bring {Widgets.Count(_chest.AcceptedKinds.Count, "kind")} of items. You can still put in anything yourself.";
    }

    private CheckBox CreateBox(ItemDefinition item)
    {
        CheckBox box = new() { Text = item.DisplayName, FocusMode = FocusModeEnum.None };
        box.AddThemeConstantOverride("icon_max_width", IconSize);
        box.Toggled += isOn => Accept(isOn ? _chest.AcceptedKinds.Append(item) : _chest.AcceptedKinds.Where(other => other != item));
        return box;
    }

    /// <summary>Ticks the whole group, or unticks it if every item of it is ticked.</summary>
    private void Toggle(IReadOnlyList<ItemDefinition> group) =>
        Accept(group.All(_chest.AcceptedKinds.Contains) ? _chest.AcceptedKinds.Except(group) : _chest.AcceptedKinds.Union(group));

    private void Accept(IEnumerable<ItemDefinition> kinds)
    {
        _chest.AcceptedKinds = kinds.OrderBy(item => item.DisplayName).ToList();
        Refresh();
    }

    private void ShowFound()
    {
        foreach ((ItemDefinition item, CheckBox box) in _boxes)
        {
            box.Visible = item.DisplayName.Contains(_search.Text.Trim(), StringComparison.OrdinalIgnoreCase);
        }
    }
}
