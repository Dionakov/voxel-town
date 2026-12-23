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
    private readonly ItemStack[] _slots = new ItemStack[SlotsCount];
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
        SelectedSlot = 0;
    }

    /// <summary>Null when the slot is empty.</summary>
    public ItemStack GetSlot(int index) => _slots[index];

    /// <summary>The stack on the cursor while the bag is open, or null.</summary>
    public ItemStack GetHeld() => _held;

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
        SetHeld(leftover == 0 ? null : new ItemStack(_held.Item, leftover));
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
        int spaceAvailable = slot?.FreeSpace ?? _held.Item.MaxStack;
        int amount = Mathf.Min(spaceAvailable, wholeStack ? _held.Count : 1);
        if (amount == 0)
            return;
        SetSlot(index, slot?.Plus(amount) ?? new ItemStack(_held.Item, amount));
        SetHeld(_held.Minus(amount));
    }

    private void SwapWithHeld(int index, ItemStack slot)
    {
        SetSlot(index, _held);
        SetHeld(slot);
    }

    public ItemStack GetSelected() => GetSlot(SelectedSlot);

    public void NextSelected() => SelectedSlot = Mathf.PosMod(SelectedSlot + 1, HotbarSize);

    public void PreviousSelected() => SelectedSlot = Mathf.PosMod(SelectedSlot - 1, HotbarSize);

    /// <summary>
    /// Tops up the stacks of the same item first, then fills empty slots. Returns how many items didn't fit.
    /// </summary>
    public int Add(ItemDefinition item, int count)
    {
        Debug.Assert(item != null);
        Debug.Assert(count >= 0);
        int[] slotIndices = Enumerable.Range(0, SlotsCount).ToArray();
        IEnumerable<int> sameItem = slotIndices.Where(index => _slots[index]?.Item == item);
        IEnumerable<int> empty = slotIndices.Where(index => _slots[index] == null);
        int remaining = count;
        foreach (int index in sameItem.Concat(empty))
        {
            ItemStack slot = _slots[index];
            int added = Mathf.Min(slot?.FreeSpace ?? item.MaxStack, remaining);
            if (added == 0)
                continue;
            SetSlot(index, slot?.Plus(added) ?? new ItemStack(item, added));
            ItemsAdded?.Invoke(index, added);
            remaining -= added;
        }
        return remaining;
    }

    public void RemoveFromSlot(int index, int count)
    {
        ItemStack slot = _slots[index];
        Debug.Assert(slot != null);
        Debug.Assert(slot.Count >= count);
        SetSlot(index, slot.Minus(count));
    }

    public int CountOf(ItemDefinition item) =>
        _slots.Where(slot => slot?.Item == item).Sum(slot => slot.Count);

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
        Godot.Collections.Array savedSlots = ReadSavedSlots(data);
        // What doesn't fit in its own slot goes wherever there's room, once every slot is loaded.
        List<ItemStack> toAdd = [];
        SetHeld(null);
        for (int index = 0; index < SlotsCount; index++)
        {
            SetSlot(index, ImportStack(index < savedSlots.Count ? savedSlots[index] : default, toAdd));
        }
        ItemStack savedHeld = ImportStack(data.GetValueOrDefault("held"), toAdd);
        if (savedHeld != null)
        {
            toAdd.Add(savedHeld);
        }
        foreach (ItemStack stack in toAdd)
        {
            int lost = Add(stack.Item, stack.Count);
            if (lost > 0)
            {
                GD.PushWarning($"Inventory: no room for {lost} {stack.Item.Id} from the save, lost");
            }
        }
        Variant savedSelected = data.GetValueOrDefault("selected_slot", 0);
        SelectedSlot = Mathf.Clamp(IsNumber(savedSelected) ? (int)savedSelected : 0, 0, HotbarSize - 1);
    }

    private static Godot.Collections.Array ReadSavedSlots(Godot.Collections.Dictionary data)
    {
        Variant saved = data.GetValueOrDefault("slots", new Godot.Collections.Array());
        if (saved.VariantType != Variant.Type.Array)
        {
            GD.PushWarning("Inventory: saved slots aren't a list, loaded an empty inventory");
            return [];
        }
        Godot.Collections.Array slots = saved.AsGodotArray();
        if (slots.Count > SlotsCount)
        {
            GD.PushWarning($"Inventory: {slots.Count} saved slots, only the first {SlotsCount} loaded");
        }
        return slots;
    }

    /// <summary>JSON has one type of number, Godot has two.</summary>
    private static bool IsNumber(Variant value) => value.VariantType is Variant.Type.Float or Variant.Type.Int;

    private static Variant ExportStack(ItemStack stack)
    {
        if (stack == null)
            return default;
        return new Godot.Collections.Array { stack.Item.Id.ToString(), stack.Count };
    }

    /// <summary>Null for an empty or unreadable slot. Adds what's above MaxStack to toAdd.</summary>
    private ItemStack ImportStack(Variant saved, List<ItemStack> toAdd)
    {
        if (saved.VariantType == Variant.Type.Nil)
            return null;
        if (saved.VariantType != Variant.Type.Array || saved.AsGodotArray() is not [var savedId, var savedCount]
            || savedId.VariantType != Variant.Type.String || !IsNumber(savedCount))
        {
            GD.PushWarning($"Inventory: unreadable saved slot {saved}, loaded as empty");
            return null;
        }
        ItemDefinition item = _items.Find((StringName)savedId);
        if (item == null)
        {
            GD.PushWarning($"Inventory: saved item '{savedId}' doesn't exist anymore, loaded as empty");
            return null;
        }
        int count = (int)savedCount;
        if (count < 1)
        {
            GD.PushWarning($"Inventory: saved count {count} of {item.Id} is below 1, loaded as empty");
            return null;
        }
        if (count > item.MaxStack)
        {
            GD.PushWarning($"Inventory: saved count {count} of {item.Id} is above max_stack {item.MaxStack}, split");
            for (int left = count - item.MaxStack; left > 0; left -= item.MaxStack)
            {
                toAdd.Add(new ItemStack(item, Mathf.Min(left, item.MaxStack)));
            }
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
