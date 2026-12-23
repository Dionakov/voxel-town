using System.Diagnostics;
using Godot;

namespace VoxelTown;

[Tool]
[GlobalClass]
public partial class BagScreen : Control
{
    public static readonly PackedScene ItemSlotScene = GD.Load<PackedScene>("res://ui/hud/item_slot.tscn");

    [ExportToolButton("Fill for editor")]
    public Callable FillForEditorButton => Callable.From(FillForEditor);

    private ItemSlot[] _slots = [];
    private Inventory? _inventory;

    public override void _Ready()
    {
        GetNode<Control>("HeldStack").Hide();
        _slots = new ItemSlot[Inventory.SlotsCount];
        for (int i = 0; i < Inventory.SlotsCount; i++)
        {
            ItemSlot slot = ItemSlotScene.Instantiate<ItemSlot>();
            int index = i; // A lambda would see the last value of i.
            slot.GuiInput += @event => OnSlotGuiInput(@event, index);
            if (i < Inventory.HotbarSize)
            {
                GetNode<HBoxContainer>("Panel/HotbarSlots").AddChild(slot);
            }
            else
            {
                GetNode<GridContainer>("Panel/BagSlots").AddChild(slot);
            }
            _slots[i] = slot;
        }
        if (!Engine.IsEditorHint())
        {
            Hide();
        }
        else
        {
            FillForEditor();
        }
    }

    public override void _Process(double _delta)
    {
        if (GetNode<Control>("HeldStack").Visible)
        {
            GetNode<Control>("HeldStack").SetGlobalPosition(GetGlobalMousePosition() - GetNode<Control>("HeldStack").Size / 2.0f);
        }
    }

    private void FillForEditor()
    {
        ItemCatalog items = ItemCatalog.Load();
        Inventory inventory = new(items);
        inventory.Add(items.Get("stone"), 57);
        inventory.Add(items.Get("dirt"), 999);
        Bind(inventory);
    }

    public override void _Input(InputEvent @event)
    {
        if (Engine.IsEditorHint())
            return;
        if (@event.IsActionPressed("toggle_inventory"))
        {
            if (Visible)
            {
                Close();
            }
            else
            {
                Open();
            }
            GetViewport().SetInputAsHandled();
        }
        else if (@event.IsActionPressed("ui_cancel") && Visible)
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
    }

    public void Open()
    {
        Show();
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    public void Close()
    {
        Hide();
        _inventory?.ReturnHeld();
        Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    public void Bind(Inventory inventory)
    {
        if (_inventory != null)
        {
            _inventory.SlotChanged -= OnInventorySlotChanged;
            _inventory.HeldChanged -= OnInventoryHeldChanged;
        }
        _inventory = inventory;
        _inventory.SlotChanged += OnInventorySlotChanged;
        _inventory.HeldChanged += OnInventoryHeldChanged;
        Redraw();
    }

    public void Redraw()
    {
        for (int i = 0; i < Inventory.SlotsCount; i++)
        {
            OnInventorySlotChanged(i);
        }
        OnInventoryHeldChanged();
    }

    private void OnSlotGuiInput(InputEvent @event, int index)
    {
        if (@event is InputEventMouseButton mouseButton && mouseButton.IsPressed())
        {
            _inventory?.ClickSlot(index, mouseButton.ButtonIndex);
        }
    }

    private void OnInventorySlotChanged(int index)
    {
        Debug.Assert(index >= 0);
        Debug.Assert(index < Inventory.SlotsCount);

        ItemSlot slot = _slots[index];
        slot.ShowStack(_inventory?.GetSlot(index));
    }

    private void OnInventoryHeldChanged()
    {
        ItemStack? held = _inventory?.GetHeld();
        if (held == null)
        {
            GetNode<Control>("HeldStack").Hide();
            GetNode<TextureRect>("HeldStack/Icon").Texture = null;
            GetNode<Label>("HeldStack/Label").Text = "";
        }
        else
        {
            GetNode<Control>("HeldStack").Show();
            GetNode<TextureRect>("HeldStack/Icon").Texture = held.Item.Icon;
            GetNode<Label>("HeldStack/Label").Text = ItemSlot.CountText(held.Count);
        }
    }
}
