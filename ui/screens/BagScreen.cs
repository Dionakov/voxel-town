using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows the bag on the left, the recipes on the right, and what the item under the mouse is used for.</summary>
public partial class BagScreen : PanelScreen
{
    private const int Columns = Inventory.HotbarSize;
    private const float FactsHeight = 112.0f;
    private const string Help = "Click: take all or put down.  Right click: half, or one.\nShift and click: from the bag to the hotbar, or back.\n1 to 9: into that slot of the hotbar.";
    private static readonly PackedScene ItemSlotScene = GD.Load<PackedScene>("res://ui/hud/item_slot.tscn");

    private readonly Inventory _inventory;
    private readonly ItemFacts _facts;
    private readonly CraftingPanel _crafting;
    private readonly ItemSlot[] _slots;
    private readonly VBoxContainer _description = new() { CustomMinimumSize = new Vector2(0.0f, FactsHeight) };
    private readonly ItemSlot _held;
    private int? _hovered;

    protected override string ToggleAction => "toggle_inventory";

    public BagScreen(Inventory inventory, ItemFacts facts, CraftingPanel crafting) : base(new Vector2(1080.0f, 540.0f))
    {
        _inventory = inventory;
        _facts = facts;
        _crafting = crafting;
        Title = "Bag and recipes";
        _slots = Enumerable.Range(0, Inventory.SlotsCount).Select(CreateSlot).ToArray();
        _held = ItemSlotScene.Instantiate<ItemSlot>();
        _held.MouseFilter = MouseFilterEnum.Ignore;

        VBoxContainer bag = new VBoxContainer().Row(
            new HBoxContainer().Row(Widgets.Text("Bag", color: Widgets.Muted).Expand(), Widgets.Button("Sort", inventory.Sort)),
            CreateGrid(_slots.Skip(Inventory.HotbarSize)),
            Widgets.Text("Hotbar", color: Widgets.Muted),
            CreateGrid(_slots.Take(Inventory.HotbarSize)),
            new HSeparator(),
            _description);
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

    protected override void OnClosed() => _inventory.ReturnHeld();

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
        else
        {
            _description.AddChild(Widgets.Paragraph(Help, Widgets.SmallFontSize, Widgets.Muted));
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
