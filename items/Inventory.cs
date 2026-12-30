using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Godot;

namespace VoxelTown;

public class Inventory
{
    public const int SlotsCount = 36;
    public const int HotbarSize = 9;

    public event Action<int>? SlotChanged;
    public event Action<int, int>? SelectedSlotChanged;
    /// <summary>
    /// Raised when Add() puts items in a slot, with the index of the slot and the number of items. The
    /// stack can be new or already there.
    /// </summary>
    public event Action<int, int>? ItemsAdded;
    public event Action? HeldChanged;

    private readonly ItemCatalog _items;
    private readonly ItemStack?[] _slots = new ItemStack?[SlotsCount];
    private ItemStack? _held;
    public int SelectedSlot
    {
        get;
        set
        {
            Debug.Assert(value >= 0);
            Debug.Assert(value < HotbarSize);
            int old = field;
            field = value;
            SelectedSlotChanged?.Invoke(old, value);
        }
    }

    public Inventory(ItemCatalog items)
    {
        _items = items;
        SelectedSlot = 0;
    }

    /// <summary>The stack in the slot. Null if the slot is empty.</summary>
    public ItemStack? GetSlot(int index) => _slots[index];

    /// <summary>The stack held by the mouse cursor while the bag is open. Null if there is none.</summary>
    public ItemStack? GetHeld() => _held;

    public void ClickSlot(int index, MouseButton button)
    {
        if (button is not MouseButton.Left and not MouseButton.Right)
            return;
        bool wholeStack = button == MouseButton.Left;
        ItemStack? slot = GetSlot(index);
        if (_held == null)
        {
            if (slot != null)
            {
                PickUp(index, slot, wholeStack);
            }
        }
        else if (slot == null || slot.Item == _held.Item)
        {
            PutDown(index, slot, _held, wholeStack);
        }
        else
        {
            SetSlot(index, _held);
            SetHeld(slot);
        }
    }

    /// <summary>
    /// Moves a stack from the hotbar to the rest of the bag, or the other way. What doesn't fit stays in its slot.
    /// </summary>
    public void MoveAcross(int index)
    {
        if (GetSlot(index) is not ItemStack stack)
            return;
        IEnumerable<int> otherPart = Enumerable.Range(0, SlotsCount).Where(other => (other < HotbarSize) != (index < HotbarSize));
        int leftover = AddTo(otherPart, stack.Item, stack.Count);
        SetSlot(index, leftover == 0 ? null : new ItemStack(stack.Item, leftover));
    }

    public void Swap(int first, int second)
    {
        ItemStack? stack = GetSlot(first);
        SetSlot(first, GetSlot(second));
        SetSlot(second, stack);
    }

    /// <summary>
    /// Selects an item, after moving it to the hotbar if it is in the rest of the bag. It takes an empty slot of the
    /// hotbar, or the selected one if there is none. Returns false if the player has none of this item.
    /// </summary>
    public bool TrySelect(ItemDefinition item)
    {
        int index = Array.FindIndex(_slots, slot => slot?.Item == item);
        if (index < 0)
            return false;
        if (index >= HotbarSize)
        {
            int empty = Array.IndexOf(_slots, null, 0, HotbarSize);
            int target = empty < 0 ? SelectedSlot : empty;
            Swap(index, target);
            index = target;
        }
        SelectedSlot = index;
        return true;
    }

    /// <summary>
    /// Sorts the bag by name and merges stacks of the same item. The hotbar doesn't change,
    /// because the player chose its order.
    /// </summary>
    public void Sort()
    {
        List<ItemStack> sorted = _slots.Skip(HotbarSize).OfType<ItemStack>()
            .GroupBy(stack => stack.Item, stack => stack.Count)
            .OrderBy(counts => counts.Key.DisplayName)
            .SelectMany(counts => ItemStack.Split(counts.Key, counts.Sum()))
            .ToList();
        for (int index = HotbarSize; index < SlotsCount; index++)
        {
            SetSlot(index, sorted.ElementAtOrDefault(index - HotbarSize));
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

    private void PutDown(int index, ItemStack? slot, ItemStack held, bool wholeStack)
    {
        int spaceAvailable = slot?.FreeSpace ?? held.Item.MaxStack;
        int amount = Mathf.Min(spaceAvailable, wholeStack ? held.Count : 1);
        if (amount == 0)
            return;
        SetSlot(index, slot?.Plus(amount) ?? new ItemStack(held.Item, amount));
        SetHeld(held.Minus(amount));
    }

    public ItemStack? GetSelected() => GetSlot(SelectedSlot);

    public void NextSelected() => SelectedSlot = Mathf.PosMod(SelectedSlot + 1, HotbarSize);

    public void PreviousSelected() => SelectedSlot = Mathf.PosMod(SelectedSlot - 1, HotbarSize);

    /// <summary>
    /// Tops up the stacks of the same item first, then fills empty slots. Returns how many items didn't fit.
    /// </summary>
    public int Add(ItemDefinition item, int count) => AddTo(Enumerable.Range(0, SlotsCount), item, count);

    private int AddTo(IEnumerable<int> slotIndices, ItemDefinition item, int count)
    {
        Debug.Assert(count >= 0);
        int[] indices = slotIndices.ToArray();
        IEnumerable<int> sameItem = indices.Where(index => _slots[index]?.Item == item);
        IEnumerable<int> empty = indices.Where(index => _slots[index] == null);
        int remaining = count;
        foreach (int index in sameItem.Concat(empty))
        {
            ItemStack? slot = _slots[index];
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
        ItemStack? slot = _slots[index];
        Debug.Assert(slot != null);
        Debug.Assert(slot.Count >= count);
        SetSlot(index, slot.Minus(count));
    }

    /// <summary>Takes items out of the slots, starting with the last one. The inventory must contain that many.</summary>
    public void Remove(ItemDefinition item, int count)
    {
        Debug.Assert(CountOf(item) >= count);
        int remaining = count;
        for (int index = SlotsCount - 1; index >= 0 && remaining > 0; index--)
        {
            ItemStack? slot = _slots[index];
            if (slot?.Item != item)
                continue;
            int removed = Mathf.Min(slot.Count, remaining);
            RemoveFromSlot(index, removed);
            remaining -= removed;
        }
    }

    public bool HasRoomFor(ItemDefinition item, int count) =>
        _slots.Sum(slot => slot == null ? item.MaxStack : slot.Item == item ? slot.FreeSpace : 0) >= count;

    public int CountOf(ItemDefinition item) =>
        _slots.OfType<ItemStack>().Where(slot => slot.Item == item).Sum(slot => slot.Count);

    /// <summary>Every kind of item in the inventory, once each, sorted by name.</summary>
    public IEnumerable<ItemDefinition> ListItems() =>
        _slots.OfType<ItemStack>().Select(slot => slot.Item).Distinct().OrderBy(item => item.DisplayName);

    public InventoryState GetState() =>
        new(_slots.Select(SavedStack.From).ToList(), SavedStack.From(_held), SelectedSlot);

    /// <summary>
    /// Replaces the content with a saved one, applying the rules: unknown ids and counts below 1 load
    /// as empty slots, counts above MaxStack are split, a held stack goes back into the slots.
    /// </summary>
    public void Restore(InventoryState state)
    {
        if (state.Slots.Count > SlotsCount)
        {
            GD.PushWarning($"Inventory: {state.Slots.Count} saved slots, only the first {SlotsCount} loaded");
        }
        // What doesn't fit in its own slot goes wherever there's room, once every slot is loaded.
        List<ItemStack> toAdd = [];
        SetHeld(null);
        for (int index = 0; index < SlotsCount; index++)
        {
            SetSlot(index, RestoreStack(state.Slots.ElementAtOrDefault(index), toAdd));
        }
        if (RestoreStack(state.Held, toAdd) is ItemStack held)
        {
            toAdd.Add(held);
        }
        foreach (ItemStack stack in toAdd)
        {
            int lost = Add(stack.Item, stack.Count);
            if (lost > 0)
            {
                GD.PushWarning($"Inventory: no room for {lost} {stack.Item.Id} from the save, lost");
            }
        }
        SelectedSlot = Mathf.Clamp(state.SelectedSlot, 0, HotbarSize - 1);
    }

    /// <summary>Null for a slot that loads as empty. Adds the items above MaxStack to toAdd.</summary>
    private ItemStack? RestoreStack(SavedStack? saved, List<ItemStack> toAdd)
    {
        if (saved == null)
            return null;
        ItemDefinition? item = _items.Find(saved.ItemId);
        if (item == null)
        {
            GD.PushWarning($"Inventory: saved item '{saved.ItemId}' doesn't exist anymore, loaded as empty");
            return null;
        }
        int count = saved.Count;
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

    private void SetSlot(int index, ItemStack? stack)
    {
        _slots[index] = stack;
        SlotChanged?.Invoke(index);
    }

    internal void SetHeld(ItemStack? stack)
    {
        _held = stack;
        HeldChanged?.Invoke();
    }
}
