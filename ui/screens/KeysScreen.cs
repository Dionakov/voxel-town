using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows what each key does.</summary>
public partial class KeysScreen : PanelScreen
{
    private const float KeyWidth = 130.0f;

    private readonly record struct KeyUse(string Text, params string[] Actions);

    private static readonly KeyUse[] Moving =
    [
        new("Walk", "move_forward", "move_left", "move_back", "move_right"),
        new("Run", "sprint"),
        new("Jump, swim or climb up", "jump"),
        new("Climb down", "fly_lower"),
    ];

    private static readonly KeyUse[] Acting =
    [
        new("Break (hold)", "break_block"),
        new("Use, pick or place. Eat (hold)", "place_block"),
        new("Take the same block in hand", "pick_block"),
        new("Change the item in hand", "hotbar_next"),
        new("Slot 1 to 9", "hotbar_1", "hotbar_9"),
    ];

    private static readonly KeyUse[] Placing =
    [
        new("Turn", "turn"),
        new("Higher, lower", "raise_design", "lower_design"),
    ];

    private static readonly KeyUse[] Opening =
    [
        new("Bag and recipes", "toggle_inventory"),
        new("Town", "toggle_town"),
        new("Designs and construction sites", "toggle_designs"),
        new("Map", "toggle_map"),
        new("Progress", "toggle_progress"),
        new("Keys", "toggle_keys"),
        new("Close or pause", "ui_cancel"),
    ];

    private readonly VBoxContainer _opening = new();

    protected override string ToggleAction => "toggle_keys";

    public KeysScreen() : base(new Vector2(760.0f, 0.0f))
    {
        Title = "Keys";
        ProcessMode = ProcessModeEnum.Always;
        Content.AddChild(new HBoxContainer().Row(
            new VBoxContainer().Row([.. CreateGroup("Move", Moving), .. CreateGroup("Act", Acting), .. CreateGroup("Furniture and buildings", Placing)]).Expand(),
            new VSeparator(),
            _opening.Expand()));
    }

    /// <summary>Lists only the screens that the player can already open.</summary>
    protected override void OnOpened()
    {
        base.OnOpened();
        Screens screens = GetParent<Screens>();
        _opening.Clear();
        _opening.Row(CreateGroup("Screens", Opening.Where(use => screens.IsUnlocked(use.Actions[0]))));
    }

    private static Control[] CreateGroup(string name, IEnumerable<KeyUse> uses) =>
        [Widgets.Heading(name), .. uses.Select(CreateRow)];

    private static Control CreateRow(KeyUse use)
    {
        HBoxContainer keys = Widgets.KeyCaps(use.Actions);
        keys.CustomMinimumSize = new Vector2(KeyWidth, 0.0f);
        return new HBoxContainer().Row(keys, Widgets.Text(use.Text));
    }
}
