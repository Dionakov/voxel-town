using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows what each key does.</summary>
public partial class KeysScreen : PanelScreen
{
    private const float KeyWidth = 130.0f;

    private readonly record struct KeyUse(string Action, string Text);

    private static readonly KeyUse[] Moving =
    [
        new("move_forward", "Forward"),
        new("move_back", "Back"),
        new("move_left", "Left"),
        new("move_right", "Right"),
        new("jump", "Jump, swim up, climb scaffolding"),
        new("fly_lower", "Climb down scaffolding"),
        new("sprint", "Run"),
    ];

    private static readonly KeyUse[] Acting =
    [
        new("break_block", "Hold to break a block"),
        new("place_block", "Use a block, pick, or place. Hold to eat"),
        new("pick_block", "Take the block you look at from your bag"),
        new("hotbar_next", "Choose what is in your hand"),
        new("hotbar_1", "First slot in your hand, up to 9"),
        new("turn", "Turn the furniture or steps you look at, or a building you are placing"),
        new("raise_design", "Raise it"),
        new("lower_design", "Lower it"),
    ];

    private static readonly KeyUse[] Opening =
    [
        new("toggle_inventory", "Bag and recipes"),
        new("toggle_town", "Town: people and stock"),
        new("toggle_designs", "Designs and construction sites"),
        new("toggle_map", "Map, to place designs from above"),
        new("toggle_progress", "Progress: goals and what they unlock"),
        new("toggle_keys", "This list"),
        new("ui_cancel", "Close a screen, or pause"),
    ];

    private readonly VBoxContainer _opening = new();

    protected override string ToggleAction => "toggle_keys";

    public KeysScreen() : base(new Vector2(820.0f, 0.0f))
    {
        Title = "Keys";
        ProcessMode = ProcessModeEnum.Always;
        Content.AddChild(new HBoxContainer().Row(
            new VBoxContainer().Row([.. CreateGroup("Move", Moving), .. CreateGroup("Act", Acting)]).Expand(),
            new VSeparator(),
            _opening.Expand()));
    }

    /// <summary>Lists only the screens that the player can already open.</summary>
    protected override void OnOpened()
    {
        base.OnOpened();
        Screens screens = GetParent<Screens>();
        _opening.Clear();
        _opening.Row(CreateGroup("Screens", Opening.Where(use => screens.IsUnlocked(use.Action))));
    }

    private static Control[] CreateGroup(string name, IEnumerable<KeyUse> uses) =>
        [Widgets.Text(name, color: Widgets.Muted), .. uses.Select(CreateRow)];

    private static Control CreateRow(KeyUse use)
    {
        Control key = Widgets.KeyCap(KeyNames.Get(use.Action));
        key.CustomMinimumSize = new Vector2(KeyWidth, 0.0f);
        return new HBoxContainer().Row(key, Widgets.Text(use.Text));
    }
}
