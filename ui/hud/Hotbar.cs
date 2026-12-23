using System.Diagnostics;
using Godot;

namespace VoxelTown;

[Tool]
[GlobalClass]
public partial class Hotbar : Control
{
    public static readonly PackedScene ItemSlotScene = GD.Load<PackedScene>("res://ui/hud/item_slot.tscn");

    private ItemSlot[] _slots = [];
    private Inventory _inventory;
    private Tween _nameTween;

    public override void _Ready()
    {
        GetNode<Label>("SelectedItemName").Hide();
        GetNode<Label>("SelectedItemName").Text = "";
        _slots = new ItemSlot[Inventory.HotbarSize];
        for (int i = 0; i < Inventory.HotbarSize; i++)
        {
            ItemSlot itemSlot = ItemSlotScene.Instantiate<ItemSlot>();
            itemSlot.MouseFilter = Control.MouseFilterEnum.Ignore;
            GetNode<HBoxContainer>("SlotContainer").AddChild(itemSlot);
            _slots[i] = itemSlot;
        }
    }

    public void Bind(Inventory inventory)
    {
        if (_inventory != null)
        {
            _inventory.SelectedSlotChanged -= OnInventorySelectedSlotChanged;
            _inventory.SlotChanged -= OnInventorySlotChanged;
            _inventory.ItemsAdded -= OnInventoryItemsAdded;
        }

        _inventory = inventory;

        _inventory.SelectedSlotChanged += OnInventorySelectedSlotChanged;
        _inventory.SlotChanged += OnInventorySlotChanged;
        _inventory.ItemsAdded += OnInventoryItemsAdded;

        Redraw();
    }

    public void Redraw()
    {
        for (int i = 0; i < Inventory.HotbarSize; i++)
        {
            OnInventorySlotChanged(i);
            _slots[i].SetSelected(i == _inventory.SelectedSlot);
        }
    }

    private void OnInventorySelectedSlotChanged(int old, int @new)
    {
        Debug.Assert(old >= 0 && old < Inventory.HotbarSize);
        Debug.Assert(@new >= 0 && @new < Inventory.HotbarSize);
        _slots[old].SetSelected(false);
        _slots[@new].SetSelected(true);
        ItemStack selectedItem = _inventory.GetSelected();
        if (selectedItem != null)
        {
            ShowSelectedItemName(selectedItem.Item.DisplayName);
        }
        else
        {
            HideSelectedItemName();
        }
    }

    private void HideSelectedItemName()
    {
        if (_nameTween != null)
        {
            _nameTween.Kill();
        }
        GetNode<Label>("SelectedItemName").Hide();
    }

    private void ShowSelectedItemName(string text)
    {
        Label label = GetNode<Label>("SelectedItemName");
        label.Text = text;
        label.Show();

        // Stop any fade that's still running, so quick hotbar scrolling doesn't stack tweens
        if (_nameTween != null)
        {
            _nameTween.Kill();
        }

        label.Modulate = label.Modulate with { A = 1.0f };
        _nameTween = label.CreateTween();
        _nameTween.TweenInterval(1.5);
        _nameTween.TweenProperty(label, "modulate:a", 0.0, 0.5);
        _nameTween.TweenCallback(Callable.From(label.Hide));
    }

    private void OnInventorySlotChanged(int index)
    {
        Debug.Assert(index >= 0);
        if (index >= Inventory.HotbarSize)
            return;

        ItemSlot slot = _slots[index];
        slot.ShowStack(_inventory.GetSlot(index));
    }

    private void OnInventoryItemsAdded(int index, int _count)
    {
        Debug.Assert(index >= 0);
        if (index >= Inventory.HotbarSize)
            return;
        Tween scaleTween = _slots[index].CreateTween();
        scaleTween.TweenProperty(_slots[index], "scale", new Vector2(1.0f, 1.0f), 0.15).From(new Vector2(1.2f, 1.2f));
    }
}
