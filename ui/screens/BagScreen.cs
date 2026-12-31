using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows the bag on the left, the recipes on the right, and what the item under the mouse is used for.</summary>
public partial class BagScreen : PanelScreen
{
    private const int Columns = Inventory.HotbarSize;
    private const string EverythingTitle = "Bag and recipes";
    private const float FactsHeight = 112.0f;
    private static readonly PackedScene ItemSlotScene = GD.Load<PackedScene>("res://ui/hud/item_slot.tscn");

    private readonly Inventory _inventory;
    private readonly ItemFacts _facts;
    private readonly CraftingPanel _crafting;
    private readonly ItemSlot[] _slots;
    private readonly VBoxContainer _description = new() { CustomMinimumSize = new Vector2(0.0f, FactsHeight) };
    private readonly ItemSlot _held;
    private readonly Button _aboutBuilding;
    private Action? _showBuilding;
    private int? _hovered;

    protected override string ToggleAction => "toggle_inventory";

    public BagScreen(Inventory inventory, ItemFacts facts, CraftingPanel crafting, Crafter crafter, ItemCatalog items) : base(new Vector2(1080.0f, 540.0f))
    {
        _inventory = inventory;
        _facts = facts;
        _crafting = crafting;
        Title = EverythingTitle;
        _aboutBuilding = Widgets.Button("Building", () => _showBuilding?.Invoke()).WithSymbol(Symbols.Home);
        _aboutBuilding.TooltipText = "What villagers need to work here";
        _aboutBuilding.Hide();
        Header.AddChild(_aboutBuilding);
        crafting.SizeFlagsVertical = SizeFlags.ExpandFill;
        _slots = Enumerable.Range(0, Inventory.SlotsCount).Select(CreateSlot).ToArray();
        _held = ItemSlotScene.Instantiate<ItemSlot>();
        _held.MouseFilter = MouseFilterEnum.Ignore;

        VBoxContainer bag = new VBoxContainer().Row(
            new HBoxContainer().Row(Widgets.Heading("Bag").Expand(), Widgets.Button("Sort", inventory.Sort)),
            CreateGrid(_slots.Skip(Inventory.HotbarSize)),
            Widgets.Heading("Hotbar"),
            CreateGrid(_slots.Take(Inventory.HotbarSize)),
            new HSeparator(),
            _description,
            new CraftingBar(crafter),
            new CraftQueue(crafter, items));
        HBoxContainer columns = new() { SizeFlagsVertical = SizeFlags.ExpandFill };
        Content.AddChild(columns.Row(bag, new VSeparator(), crafting.Expand()));
        AddChild(_held);

        inventory.SlotChanged += _ => RefreshSoon();
        inventory.HeldChanged += ShowHeld;
    }

    public override void _Ready()
    {
        _held.AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
        ShowHeld();
    }

    /// <summary>Opens the screen with only the recipes of one station.</summary>
    /// <param name="showBuilding">Shows the building around the station. Null if the station isn't part of a building.</param>
    public void OpenAt(BlockType station, Action? showBuilding)
    {
        Title = station.Name;
        _crafting.Station = station.Key;
        _showBuilding = showBuilding;
        _aboutBuilding.Visible = showBuilding != null;
        Open();
    }

    private ItemSlot CreateSlot(int index)
    {
        ItemSlot slot = ItemSlotScene.Instantiate<ItemSlot>();
        slot.GuiInput += @event => OnSlotInput(@event, index);
        slot.MouseEntered += () => Hover(index);
        slot.MouseExited += () => Hover(null);
        return slot;
    }

    private static GridContainer CreateGrid(IEnumerable<ItemSlot> slots)
    {
        GridContainer grid = new() { Columns = Columns };
        foreach (ItemSlot slot in slots)
        {
            grid.AddChild(slot);
        }
        return grid;
    }

    public override void _Process(double delta)
    {
        base._Process(delta);
        _held.GlobalPosition = GetGlobalMousePosition() - _held.Size / 2.0f;
    }

    /// <summary>Pressing a number key moves the item under the mouse to that slot of the hotbar.</summary>
    public override void _Input(InputEvent @event)
    {
        base._Input(@event);
        if (!Visible || _hovered is not int hovered)
            return;
        foreach (int hotbarSlot in Enumerable.Range(0, Inventory.HotbarSize).Where(slot => @event.IsActionPressed($"hotbar_{slot + 1}")))
        {
            _inventory.Swap(hovered, hotbarSlot);
        }
    }

    protected override void OnClosed()
    {
        _inventory.ReturnHeld();
        Title = EverythingTitle;
        _crafting.Station = null;
        _aboutBuilding.Hide();
    }

    protected override void Refresh()
    {
        for (int index = 0; index < _slots.Length; index++)
        {
            _slots[index].ShowStack(_inventory.GetSlot(index));
            _slots[index].SetSelected(index == _inventory.SelectedSlot || index == _hovered);
        }
        _crafting.Refresh();
        ShowDescription();
    }

    private void Hover(int? index)
    {
        _hovered = index;
        RefreshSoon();
    }

    private void OnSlotInput(InputEvent @event, int index)
    {
        if (@event is not InputEventMouseButton { Pressed: true } click)
            return;
        if (click is { ShiftPressed: true, ButtonIndex: MouseButton.Left })
        {
            _inventory.MoveAcross(index);
        }
        else
        {
            _inventory.ClickSlot(index, click.ButtonIndex);
        }
    }

    private void ShowDescription()
    {
        _description.Clear();
        ItemStack? stack = _inventory.GetHeld() ?? (_hovered is int index ? _inventory.GetSlot(index) : null);
        if (stack?.Item is ItemDefinition item)
        {
            _description.AddChild(Widgets.Text($"{item.DisplayName}  ({_inventory.CountOf(item) + (_inventory.GetHeld() == stack ? stack.Count : 0)} in all)"));
            _description.AddChild(Widgets.Paragraph(string.Join("\n", _facts.List(item)), Widgets.SmallFontSize, Widgets.Muted));
        }
    }

    private void ShowHeld()
    {
        ItemStack? held = _inventory.GetHeld();
        _held.Visible = held != null;
        _held.ShowStack(held);
        RefreshSoon();
    }
}
