using System;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Moves items between the bag and a chest.</summary>
public partial class ChestScreen : PanelScreen
{
    private const float HeadingHeight = 34.0f;

    private readonly Chests _chests;
    private readonly Inventory _inventory;
    private readonly RowList<ItemDefinition, StackRow> _bagRows;
    private readonly RowList<ItemDefinition, StackRow> _chestRows;
    private readonly Button _putSameKinds;
    private readonly Button _putEverything;
    private readonly Label _emptyBag = Widgets.Paragraph("Nothing to put in the chest.", Widgets.SmallFontSize, Widgets.Muted);
    private readonly Label _emptyChest = Widgets.Paragraph("Empty. Villagers take what they need from chests, and bring here what they make.", Widgets.SmallFontSize, Widgets.Muted);
    private readonly Label _space = Widgets.Text();
    private readonly CheckButton _isLimited = new() { Text = "Villagers only bring what is in it now", FocusMode = FocusModeEnum.None };
    private readonly Label _acceptedKinds = Widgets.Paragraph("", Widgets.SmallFontSize, Widgets.Muted);
    private Chest _chest = null!;
    private ChestMoves _moves = null!;
    private Vector3I _position;

    public ChestScreen(Chests chests, Inventory inventory) : base(new Vector2(960.0f, 540.0f))
    {
        _chests = chests;
        _inventory = inventory;
        Title = "Chest";
        _isLimited.Pressed += ToggleLimit;
        _putSameKinds = Widgets.Button("Put the same kinds", () => Move(() => _moves.PutSameKinds()));
        _putEverything = Widgets.Button("Put all but tools", () => Move(() => _moves.PutEverything()));
        VBoxContainer bag = new VBoxContainer().Row();
        VBoxContainer content = new VBoxContainer().Row();
        _bagRows = new RowList<ItemDefinition, StackRow>(
            bag,
            item => new StackRow(item, "Put", inventory.CountOf, count => Move(() => _moves.Put(item, count))),
            row => row.Refresh());
        _chestRows = new RowList<ItemDefinition, StackRow>(
            content,
            item => new StackRow(item, "Take", shown => _chest.CountOf(shown), count => Move(() => _moves.Take(item, count))),
            row => row.Refresh());
        HBoxContainer columns = new() { SizeFlagsVertical = SizeFlags.ExpandFill };
        Content.AddChild(columns.Row(
            CreateColumn(new HBoxContainer().Row(Widgets.Text("In your bag", color: Widgets.Muted).Expand(), _putSameKinds, _putEverything), _emptyBag, bag),
            new VSeparator(),
            CreateColumn(new HBoxContainer().Row(Widgets.Text("In the chest", color: Widgets.Muted).Expand(), _space), _emptyChest, content).Row(_isLimited, _acceptedKinds)));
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
        ShowLimit();
        _emptyBag.Visible = bag.Length == 0;
        _emptyChest.Visible = chest.IsEmpty;
        _putEverything.Disabled = bag.All(item => item.Tool != null) || chest.FreeSpace == 0;
        _putSameKinds.Disabled = chest.FreeSpace == 0 || !bag.Any(item => item.Tool == null && chest.CountOf(item) > 0);
        _space.Text = chest.FreeSpace == 0 ? "Full" : $"{Chest.Capacity - chest.FreeSpace} of {Chest.Capacity}";
        _space.AddThemeColorOverride("font_color", chest.FreeSpace == 0 ? Widgets.Bad : Widgets.Muted);
    }

    private void ShowLimit()
    {
        bool isLimited = _chest.AcceptedKinds.Count > 0;
        _isLimited.SetPressedNoSignal(isLimited);
        _isLimited.Disabled = !isLimited && _chest.IsEmpty;
        _isLimited.TooltipText = _isLimited.Disabled ? "Put one of each item that it should store in the chest first" : "You can still put in anything";
        _acceptedKinds.Visible = isLimited;
        _acceptedKinds.Text = $"They only bring: {string.Join(", ", _chest.AcceptedKinds.Select(item => item.DisplayName.ToLower()))}";
    }

    private void ToggleLimit()
    {
        _chest.AcceptedKinds = _isLimited.ButtonPressed ? _chest.Counts.Keys.OrderBy(item => item.DisplayName).ToList() : [];
        Refresh();
    }

    private static VBoxContainer CreateColumn(HBoxContainer heading, Label emptyText, VBoxContainer rows)
    {
        heading.CustomMinimumSize = new Vector2(0.0f, HeadingHeight);
        ScrollContainer scroll = Widgets.Scroll(rows);
        scroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        return new VBoxContainer().Row(heading, emptyText, scroll).Expand();
    }

    private void Move(Action move)
    {
        move();
        Refresh();
    }
}
