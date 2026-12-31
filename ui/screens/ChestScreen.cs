using System;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Moves items between the bag and a chest.</summary>
public partial class ChestScreen : PanelScreen
{
    private const float HeadingHeight = 34.0f;
    private const int Columns = 5;
    /// <summary>How many of the accepted kinds of items to name at most.</summary>
    private const int NamedKinds = 4;

    private readonly Chests _chests;
    private readonly Inventory _inventory;
    private readonly RowList<ItemDefinition, ItemTile> _bagRows;
    private readonly RowList<ItemDefinition, ItemTile> _chestRows;
    private readonly Button _putSameKinds;
    private readonly Button _putEverything;
    private readonly Label _emptyBag = Widgets.Paragraph("Empty", Widgets.SmallFontSize, Widgets.Muted);
    private readonly Label _emptyChest = Widgets.Paragraph("Empty. Villagers bring here what they make.", Widgets.SmallFontSize, Widgets.Muted);
    private readonly Label _space = Widgets.Text();
    private readonly Label _limit = Widgets.Paragraph("", Widgets.SmallFontSize, Widgets.Muted);
    private Chest _chest = null!;
    private ChestMoves _moves = null!;
    private Vector3I _position;

    public ChestScreen(Chests chests, Inventory inventory, ChestLimitScreen limitScreen) : base(new Vector2(960.0f, 540.0f))
    {
        _chests = chests;
        _inventory = inventory;
        Title = "Chest";
        Button chooseLimit = Widgets.Button("Change", () =>
        {
            limitScreen.Choose(_chest);
            limitScreen.OpenOver(this);
        });
        _putSameKinds = Widgets.Button("Put same kinds", () => Move(() => _moves.PutSameKinds()));
        _putEverything = Widgets.Button("Put all but tools", () => Move(() => _moves.PutEverything()));
        GridContainer bag = new() { Columns = Columns };
        GridContainer content = new() { Columns = Columns };
        _bagRows = new RowList<ItemDefinition, ItemTile>(
            bag,
            item => new ItemTile(item, inventory.CountOf, count => Move(() => _moves.Put(item, count))),
            row => row.Refresh());
        _chestRows = new RowList<ItemDefinition, ItemTile>(
            content,
            item => new ItemTile(item, shown => _chest.CountOf(shown), count => Move(() => _moves.Take(item, count))),
            row => row.Refresh());
        HBoxContainer columns = new() { SizeFlagsVertical = SizeFlags.ExpandFill };
        Content.AddChild(columns.Row(
            CreateColumn(new HBoxContainer().Row(Widgets.Heading("In your bag").Expand(), _putSameKinds, _putEverything), _emptyBag, bag),
            new VSeparator(),
            CreateColumn(new HBoxContainer().Row(Widgets.Heading("In the chest").Expand(), _space), _emptyChest, content).Row(new HBoxContainer().Row(_limit, chooseLimit))));
        Content.AddChild(CreateClickHints());
    }

    public void Show(Vector3I position)
    {
        _position = position;
        Open();
    }

    protected override void Refresh()
    {
        if (_chests.Find(_position) is not Chest chest)
        {
            Close();
            return;
        }
        if (chest != _chest)
        {
            _chest = chest;
            _moves = new ChestMoves(_inventory, chest);
        }
        ItemDefinition[] bag = _inventory.ListItems().ToArray();
        _bagRows.Show(bag);
        _chestRows.Show(chest.Counts.Keys.OrderBy(item => item.DisplayName));
        _limit.Text = DescribeLimit(chest);
        _emptyBag.Visible = bag.Length == 0;
        _emptyChest.Visible = chest.IsEmpty;
        _putEverything.Disabled = bag.All(item => item.Tool != null) || chest.FreeSpace == 0;
        _putSameKinds.Disabled = chest.FreeSpace == 0 || !bag.Any(item => item.Tool == null && chest.CountOf(item) > 0);
        _space.Text = chest.FreeSpace == 0 ? "Full" : $"{Chest.Capacity - chest.FreeSpace} / {Chest.Capacity}";
        _space.AddThemeColorOverride("font_color", chest.FreeSpace == 0 ? Widgets.Bad : Widgets.Muted);
    }

    private static string DescribeLimit(Chest chest)
    {
        if (chest.AcceptedKinds.Count == 0)
            return "Villagers bring anything";
        string names = string.Join(", ", chest.AcceptedKinds.Take(NamedKinds).Select(item => item.DisplayName.ToLower()));
        return $"Villagers bring only {names}{(chest.AcceptedKinds.Count > NamedKinds ? $" and {chest.AcceptedKinds.Count - NamedKinds} more" : "")}";
    }

    private static VBoxContainer CreateColumn(HBoxContainer heading, Label emptyText, GridContainer items)
    {
        heading.CustomMinimumSize = new Vector2(0.0f, HeadingHeight);
        ScrollContainer scroll = Widgets.Scroll(items);
        scroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        return new VBoxContainer().Row(heading, emptyText, scroll).Expand();
    }

    private static HBoxContainer CreateClickHints() => new HBoxContainer().Row(
        Widgets.KeyCap("Click"),
        CreateHint("all"),
        Widgets.KeyCap("Shift + click"),
        CreateHint($"{ItemTile.Some}"),
        Widgets.KeyCap("Right click"),
        CreateHint("1"));

    private static Label CreateHint(string text) => Widgets.Text(text, Widgets.SmallFontSize, Widgets.Muted);

    private void Move(Action move)
    {
        move();
        Refresh();
    }
}
