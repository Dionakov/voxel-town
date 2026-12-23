using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System;
using Godot;

namespace VoxelTown;

public class Inventory : ISavedPart
{
    public const int SlotsCount = 36;
    public const int HotbarSize = 9;

    public event Action<int> SlotChanged;
    public event Action<int, int> SelectedSlotChanged;
    /// <summary>Add() put count items in this slot (a new stack or a top-up).</summary>
    public event Action<int, int> ItemsAdded;
    public event Action HeldChanged;

    private readonly ItemCatalog _items;
    private readonly ItemStack[] _slots = [];
    private int _revision;
    private ItemStack _held;
    public int SelectedSlot
    {
        get;
        set
        {
            Debug.Assert(value >= 0);
            Debug.Assert(value < HotbarSize);
            int old = field;
            field = value;
            _revision += 1;
            SelectedSlotChanged?.Invoke(old, value);
        }
    }

    public Inventory(ItemCatalog items)
    {
        _items = items;
        _slots = new ItemStack[SlotsCount];
        Array.Fill(_slots, null);
        SelectedSlot = 0;
    }

    public ItemStack GetSlot(int index)
    {
        ItemStack slot = _slots[index];
        if (slot == null)
            return null;
        return slot.Duplicate();
    }

    /// <summary>The stack on the cursor while the bag is open, or null. A copy: only the inventory changes it.</summary>
    public ItemStack GetHeld()
    {
        if (_held == null)
            return null;
        return _held.Duplicate();
    }

    public void ClickSlot(int index, MouseButton button)
    {
        if (button != MouseButton.Left && button != MouseButton.Right)
            return;
        bool wholeStack = button == MouseButton.Left;
        ItemStack slot = GetSlot(index);
        if (_held == null && slot == null)
            return;
        if (_held == null)
        {
            PickUp(index, slot, wholeStack);
        }
        else if (slot == null || slot.Item == _held.Item)
        {
            PutDown(index, slot, wholeStack);
        }
        else
        {
            SwapWithHeld(index, slot);
        }
    }

    public int ReturnHeld()
    {
        if (_held == null)
            return 0;
        int leftover = Add(_held.Item, _held.Count);
        SetHeld(Without(_held, _held.Count - leftover));
        return leftover;
    }

    private void PickUp(int index, ItemStack slot, bool wholeStack)
    {
        int amount = wholeStack ? slot.Count : Mathf.CeilToInt(slot.Count / 2.0);
        SetHeld(new ItemStack(slot.Item, amount));
        RemoveFromSlot(index, amount);
    }

    private void PutDown(int index, ItemStack slot, bool wholeStack)
    {
        int slotCount = slot != null ? slot.Count : 0;
        int spaceAvailable = _held.Item.MaxStack - slotCount;
        int amount = Mathf.Min(spaceAvailable, wholeStack ? _held.Count : 1);
        if (amount == 0)
            return;
        SetSlot(index, new ItemStack(_held.Item, slotCount + amount));
        SetHeld(Without(_held, amount));
    }

    private void SwapWithHeld(int index, ItemStack slot)
    {
        SetSlot(index, _held.Duplicate());
        SetHeld(slot);
    }

    private static ItemStack Without(ItemStack stack, int amount)
    {
        if (stack.Count == amount)
            return null;
        return new ItemStack(stack.Item, stack.Count - amount);
    }

    public ItemStack GetSelected() => GetSlot(SelectedSlot);

    public void NextSelected()
    {
        if (SelectedSlot == HotbarSize - 1)
        {
            SelectedSlot = 0;
        }
        else
        {
            SelectedSlot += 1;
        }
    }

    public void PreviousSelected()
    {
        if (SelectedSlot == 0)
        {
            SelectedSlot = HotbarSize - 1;
        }
        else
        {
            SelectedSlot -= 1;
        }
    }

    /// <summary>Returns the number of leftover items that could not be added when the inventory is full</summary>
    public int Add(ItemDefinition item, int count)
    {
        Debug.Assert(item != null);
        Debug.Assert(count >= 0);

        int remaining = count;
        for (int i = 0; i < SlotsCount; i++)
        {
            if (remaining == 0)
                return 0;
            ItemStack slot = _slots[i];
            if (slot != null && slot.Item == item && slot.Count < item.MaxStack)
            {
                int spaceAvailable = item.MaxStack - slot.Count;
                int toAdd = Mathf.Min(spaceAvailable, remaining);
                ItemStack newStack = slot.Duplicate();
                newStack.Count += toAdd;
                SetSlot(i, newStack);
                ItemsAdded?.Invoke(i, toAdd);
                remaining -= toAdd;
            }
        }

        for (int i = 0; i < SlotsCount; i++)
        {
            if (remaining == 0)
                return 0;
            ItemStack slot = _slots[i];
            if (slot == null)
            {
                int spaceAvailable = item.MaxStack;
                int toAdd = Mathf.Min(spaceAvailable, remaining);
                SetSlot(i, new ItemStack(item, toAdd));
                ItemsAdded?.Invoke(i, toAdd);
                remaining -= toAdd;
            }
        }

        return remaining;
    }

    public void RemoveFromSlot(int index, int count)
    {
        ItemStack slot = _slots[index];
        Debug.Assert(slot != null);
        Debug.Assert(slot.Count >= count);

        if (slot.Count == count)
        {
            SetSlot(index, null);
            return;
        }

        ItemStack newSlot = slot.Duplicate();
        newSlot.Count -= count;
        SetSlot(index, newSlot);
    }

    public int CountOf(ItemDefinition item)
    {
        int count = 0;
        foreach (ItemStack slot in _slots)
        {
            if (slot != null && slot.Item == item)
            {
                count += slot.Count;
            }
        }
        return count;
    }

    public int GetRevision() => _revision;

    /// <summary>Plain data for the save: item ids and counts, never objects.</summary>
    public Godot.Collections.Dictionary ExportData()
    {
        return new()
        {
            ["selected_slot"] = SelectedSlot,
            ["slots"] = new Godot.Collections.Array(_slots.Select(ExportStack)),
            ["held"] = ExportStack(_held),
        };
    }

    /// <summary>
    /// Replaces the content with saved data, applying the rules: unknown ids and counts below 1 load
    /// as empty slots, counts above MaxStack are split, a held stack goes back into the slots.
    /// </summary>
    public void ImportData(Godot.Collections.Dictionary data)
    {
        List<Godot.Collections.Array> toAdd = [];
        Variant savedSlots = data.GetValueOrDefault("slots", new Godot.Collections.Array());
        if (savedSlots.VariantType != Variant.Type.Array)
        {
            GD.PushWarning("Inventory: saved slots aren't a list, loaded an empty inventory");
            savedSlots = new Godot.Collections.Array();
        }
        if (savedSlots.AsGodotArray().Count > SlotsCount)
        {
            GD.PushWarning($"Inventory: {savedSlots.AsGodotArray().Count} saved slots, only the first {SlotsCount} loaded");
        }
        SetHeld(null);
        for (int index = 0; index < SlotsCount; index++)
        {
            Variant entry = index < savedSlots.AsGodotArray().Count ? savedSlots.AsGodotArray()[index] : default;
            SetSlot(index, ImportStack(entry, toAdd));
        }
        ItemStack savedHeld = ImportStack(data.GetValueOrDefault("held"), toAdd);
        if (savedHeld != null)
        {
            toAdd.Add([savedHeld.Item, savedHeld.Count]);
        }
        foreach (Godot.Collections.Array pair in toAdd)
        {
            int lost = Add((ItemDefinition)pair[0], (int)pair[1]);
            if (lost > 0)
            {
                GD.PushWarning($"Inventory: no room for {lost} {((ItemDefinition)pair[0]).Id} from the save, lost");
            }
        }
        Variant savedSelected = data.GetValueOrDefault("selected_slot", 0);
        int selected = savedSelected.VariantType == Variant.Type.Float || savedSelected.VariantType == Variant.Type.Int ? (int)savedSelected : 0;
        SelectedSlot = Mathf.Clamp(selected, 0, HotbarSize - 1);
    }

    private static Variant ExportStack(ItemStack stack)
    {
        if (stack == null)
            return default;
        return new Godot.Collections.Array { stack.Item.Id.ToString(), stack.Count };
    }

    private ItemStack ImportStack(Variant entry, List<Godot.Collections.Array> toAdd)
    {
        if (entry.VariantType == Variant.Type.Nil)
            return null;
        if (entry.VariantType != Variant.Type.Array || entry.AsGodotArray().Count != 2 || entry.AsGodotArray()[0].VariantType != Variant.Type.String
            || !(entry.AsGodotArray()[1].VariantType == Variant.Type.Float || entry.AsGodotArray()[1].VariantType == Variant.Type.Int))
        {
            GD.PushWarning($"Inventory: unreadable saved slot {entry}, loaded as empty");
            return null;
        }
        ItemDefinition item = _items.Find((StringName)entry.AsGodotArray()[0]);
        if (item == null)
        {
            GD.PushWarning($"Inventory: saved item '{entry.AsGodotArray()[0]}' doesn't exist anymore, loaded as empty");
            return null;
        }
        int count = (int)entry.AsGodotArray()[1];
        if (count < 1)
        {
            GD.PushWarning($"Inventory: saved count {count} of {item.Id} is below 1, loaded as empty");
            return null;
        }
        if (count > item.MaxStack)
        {
            GD.PushWarning($"Inventory: saved count {count} of {item.Id} is above max_stack {item.MaxStack}, split");
            toAdd.Add([item, count - item.MaxStack]);
        }
        return new ItemStack(item, Mathf.Min(count, item.MaxStack));
    }

    private void SetSlot(int index, ItemStack stack)
    {
        _slots[index] = stack;
        _revision += 1;
        SlotChanged?.Invoke(index);
    }

    internal void SetHeld(ItemStack stack)
    {
        _held = stack;
        _revision += 1;
        HeldChanged?.Invoke();
    }
}
