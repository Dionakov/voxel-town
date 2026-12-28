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
        new("jump", "Jump, swim up"),
        new("sprint", "Run"),
    ];

    private static readonly KeyUse[] Acting =
    [
        new("break_block", "Hold to break a block"),
        new("place_block", "Use a block, pick, eat, or place"),
        new("hotbar_next", "Choose what is in your hand"),
        new("hotbar_1", "First slot in your hand, up to 9"),
        new("turn_design", "Turn a building you are placing"),
        new("raise_design", "Raise it"),
        new("lower_design", "Lower it"),
    ];

    private static readonly KeyUse[] Opening =
    [
        new("toggle_inventory", "Bag and recipes"),
        new("toggle_town", "Town: people and stock"),
        new("toggle_designs", "Designs and construction sites"),
        new("toggle_map", "Map, to place designs from above"),
        new("toggle_keys", "This list"),
        new("ui_cancel", "Close a screen, or pause"),
    ];

    private static readonly KeyUse[] Testing =
    [
        new("debug_give_kit", "1,000 Toxels and materials"),
        new("debug_build_home", "A home to copy, and a full chest"),
        new("debug_build_town", "A whole town at work around you"),
        new("debug_give_decorations", "Get everything to decorate with"),
        new("debug_finish_stage", "Finish the stage"),
        new("debug_fast_forward", "Time goes 5 times as fast"),
        new("debug_add_villager", "Add a villager"),
        new("debug_toggle_fly_mode", "Fly"),
        new("toggle_debug", "Numbers for the developer"),
    ];

    protected override string ToggleAction => "toggle_keys";

    public KeysScreen() : base(new Vector2(820.0f, 0.0f))
    {
        Title = "Keys";
        ProcessMode = ProcessModeEnum.Always;
        Content.AddChild(new HBoxContainer().Row(
            new VBoxContainer().Row([.. CreateGroup("Move", Moving), .. CreateGroup("Act", Acting)]).Expand(),
            new VSeparator(),
            new VBoxContainer().Row([.. CreateGroup("Screens", Opening), .. CreateGroup("To test the game", Testing)]).Expand()));
    }

    private static Control[] CreateGroup(string name, KeyUse[] uses) =>
        [Widgets.Text(name, color: Widgets.Muted), .. uses.Select(CreateRow)];

    private static Control CreateRow(KeyUse use)
    {
        Control key = Widgets.KeyCap(KeyNames.Get(use.Action));
        key.CustomMinimumSize = new Vector2(KeyWidth, 0.0f);
        return new HBoxContainer().Row(key, Widgets.Text(use.Text));
    }
}
