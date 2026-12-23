using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public partial class InventoryTest
{
    public const MouseButton Left = MouseButton.Left;
    public const MouseButton Right = MouseButton.Right;
    public const string Empty = "empty";

    [TestCase]
    public void SlotsStartEmpty()
    {
        Inventory inventory = new(TestContent.Items);
        List<int> occupied = Enumerable.Range(0, Inventory.SlotsCount).Where(index => inventory.GetSlot(index) != null).ToList();
        AssertThat(occupied).IsEmpty();
    }

    [TestCase]
    public void AddFillsFirstEmptySlots()
    {
        Inventory inventory = new(TestContent.Items);
        AssertThat(inventory.Add(Item("stone"), 50)).IsZero();
        AssertThat(inventory.Add(Item("dirt"), 55)).IsZero();
        AssertThat(DescribeSlots(inventory, 2)).ContainsExactly("stone x50", "dirt x55");
    }

    [TestCase]
    public void AddTopsUpExistingStacksFirst()
    {
        Inventory inventory = InventoryWith(["stone x50", "dirt x55"]);
        AssertThat(inventory.Add(Item("stone"), 100)).IsZero();
        AssertThat(DescribeSlots(inventory, 3)).ContainsExactly("stone x100", "dirt x55", "stone x50");
    }

    [TestCase]
    public void AddReturnsLeftoverWhenFull()
    {
        Inventory inventory = new(TestContent.Items);
        for (int i = 0; i < Inventory.SlotsCount - 1; i++)
        {
            inventory.Add(Item("stone"), 100);
        }
        AssertThat(inventory.Add(Item("stone"), 50)).AppendFailureMessage("last slot takes what fits").IsZero();
        AssertThat(inventory.Add(Item("stone"), 100)).IsEqual(50);
    }

    [TestCase]
    public void MoveAcrossGoesToTheOtherPartOfTheBag()
    {
        Inventory inventory = InventoryWith(["stone x50"]);
        inventory.MoveAcross(0);
        AssertThat(inventory.GetSlot(0)).IsNull();
        AssertThat(Describe(inventory.GetSlot(Inventory.HotbarSize))).IsEqual("stone x50");
        inventory.MoveAcross(Inventory.HotbarSize);
        AssertThat(Describe(inventory.GetSlot(0))).IsEqual("stone x50");
    }

    [TestCase]
    public void MoveAcrossLeavesWhatDoesNotFit()
    {
        Inventory inventory = new(TestContent.Items);
        inventory.Add(Item("stone"), 100 * Inventory.SlotsCount);
        inventory.RemoveFromSlot(Inventory.HotbarSize, 30);
        inventory.MoveAcross(0);
        AssertThat(Describe(inventory.GetSlot(0))).IsEqual("stone x70");
        AssertThat(Describe(inventory.GetSlot(Inventory.HotbarSize))).IsEqual("stone x100");
    }

    [TestCase]
    public void SortMergesTheBagAndLeavesTheHotbar()
    {
        Inventory inventory = InventoryWith(["stone x50", "dirt x55"]);
        inventory.Add(Item("stone"), 60);
        inventory.Swap(1, Inventory.HotbarSize + 5);
        inventory.Swap(2, Inventory.HotbarSize + 3);
        inventory.Sort();
        AssertThat(Describe(inventory.GetSlot(0))).IsEqual("stone x100");
        AssertThat(Describe(inventory.GetSlot(Inventory.HotbarSize))).IsEqual("dirt x55");
        AssertThat(Describe(inventory.GetSlot(Inventory.HotbarSize + 1))).IsEqual("stone x10");
        AssertThat(inventory.GetSlot(Inventory.HotbarSize + 5)).IsNull();
    }

    [TestCase]
    public void AStackDoesNotChangeAfterItIsRead()
    {
        Inventory inventory = InventoryWith(["stone x50"]);
        ItemStack? before = inventory.GetSlot(0);
        inventory.Add(Item("stone"), 30);
        AssertThat(Describe(before)).IsEqual("stone x50");
        AssertThat(Describe(inventory.GetSlot(0))).IsEqual("stone x80");
    }

    [TestCase]
    public void RemoveFromSlotReducesCount()
    {
        Inventory inventory = InventoryWith(["stone x50"]);
        inventory.RemoveFromSlot(0, 20);
        AssertThat(Describe(inventory.GetSlot(0))).IsEqual("stone x30");
    }

    [TestCase]
    public void RemoveFromSlotEmptiesSlotAtZero()
    {
        Inventory inventory = InventoryWith(["stone x50"]);
        inventory.RemoveFromSlot(0, 50);
        AssertThat(Describe(inventory.GetSlot(0))).IsEqual(Empty);
    }

    [TestCase]
    public void CountOf()
    {
        Inventory inventory = new(TestContent.Items);
        AssertThat(inventory.CountOf(Item("stone"))).IsZero();
        inventory.Add(Item("stone"), 150);
        inventory.Add(Item("dirt"), 55);
        AssertThat(inventory.CountOf(Item("stone"))).IsEqual(150);
        AssertThat(inventory.CountOf(Item("dirt"))).IsEqual(55);
    }

    [TestCase]
    public void ClickSlotEmitsSignals()
    {
        Inventory inventory = InventoryWith(["stone x50"]);
        List<int> changedSlots = [];
        List<int> heldChanges = [0];
        inventory.SlotChanged += index => changedSlots.Add(index);
        inventory.HeldChanged += () => heldChanges[0] += 1;
        inventory.ClickSlot(0, Left);
        AssertThat(changedSlots).ContainsExactly(0);
        AssertThat(heldChanges[0]).IsGreater(0);
    }

    [TestCase]
    public void AddEmitsItemsAddedPerSlot()
    {
        Inventory inventory = InventoryWith(["stone x90"]);
        List<string> added = [];
        inventory.ItemsAdded += (index, count) => added.Add($"{index}+{count}");
        inventory.Add(Item("stone"), 30);
        AssertThat(added).ContainsExactly("0+10", "1+20");
    }

    [TestCase]
    public void ReturnHeldWithNothingHeld()
    {
        Inventory inventory = InventoryWith(["stone x50"]);
        AssertThat(inventory.ReturnHeld()).IsZero();
        AssertThat(Describe(inventory.GetHeld())).IsEqual(Empty);
        AssertThat(Describe(inventory.GetSlot(0))).IsEqual("stone x50");
    }

    [TestCase]
    public void ReturnHeldToEmptyInventory()
    {
        Inventory inventory = new(TestContent.Items);
        inventory.SetHeld(Parse("stone x30"));
        AssertThat(inventory.ReturnHeld()).IsZero();
        AssertThat(Describe(inventory.GetHeld())).IsEqual(Empty);
        AssertThat(Describe(inventory.GetSlot(0))).IsEqual("stone x30");
    }

    [TestCase]
    public void ReturnHeldTopsUpExistingStacksFirst()
    {
        Inventory inventory = InventoryWith(["dirt x10", "stone x90"]);
        inventory.SetHeld(Parse("stone x30"));
        inventory.ReturnHeld();
        AssertThat(Describe(inventory.GetHeld())).IsEqual(Empty);
        AssertThat(DescribeSlots(inventory, 3)).ContainsExactly("dirt x10", "stone x100", "stone x20");
    }

    [TestCase]
    public void ReturnHeldKeepsLeftoverWhenFull()
    {
        Inventory inventory = new(TestContent.Items);
        for (int i = 0; i < Inventory.SlotsCount - 1; i++)
        {
            inventory.Add(Item("dirt"), 100);
        }
        inventory.Add(Item("stone"), 90);
        inventory.SetHeld(Parse("stone x30"));
        AssertThat(inventory.ReturnHeld()).IsEqual(20);
        AssertThat(Describe(inventory.GetHeld())).IsEqual("stone x20");
        AssertThat(Describe(inventory.GetSlot(Inventory.SlotsCount - 1))).IsEqual("stone x100");
    }

    [TestCase]
    public void ExportImportRoundTripThroughJson()
    {
        Inventory original = InventoryWith(["stone x50", "dirt x55"]);
        original.SelectedSlot = 6;
        Godot.Collections.Dictionary data = (Godot.Collections.Dictionary)Json.ParseString(Json.Stringify(original.GetState().Export()));
        Inventory loaded = new(TestContent.Items);
        loaded.Restore(InventoryState.Import(data));
        AssertThat(DescribeSlots(loaded, 3)).ContainsExactly("stone x50", "dirt x55", Empty);
        AssertThat(loaded.SelectedSlot).IsEqual(6);
    }

    [TestCase]
    public void ImportPutsHeldBackInSlots()
    {
        Inventory original = InventoryWith(["stone x50"]);
        original.SetHeld(Parse("dirt x10"));
        Inventory loaded = new(TestContent.Items);
        loaded.Restore(original.GetState());
        AssertThat(DescribeSlots(loaded, 2)).ContainsExactly("stone x50", "dirt x10");
        AssertThat(Describe(loaded.GetHeld())).IsEqual(Empty);
    }

    [TestCase]
    public void ImportUnknownItemLoadsAsEmpty()
    {
        Inventory inventory = new(TestContent.Items);
        inventory.Restore(InventoryState.Import(new() { ["slots"] = new Godot.Collections.Array { new Godot.Collections.Array { "unobtainium", 5 }, new Godot.Collections.Array { "stone", 3 } } }));
        AssertThat(DescribeSlots(inventory, 2)).ContainsExactly(Empty, "stone x3");
    }

    [TestCase]
    public void ImportSplitsCountAboveMaxStack()
    {
        Inventory inventory = new(TestContent.Items);
        inventory.Restore(InventoryState.Import(new() { ["slots"] = new Godot.Collections.Array { new Godot.Collections.Array { "stone", 250 }, default, new Godot.Collections.Array { "dirt", 5 } } }));
        AssertThat(DescribeSlots(inventory, 4)).ContainsExactly("stone x100", "stone x100", "dirt x5", "stone x50");
        AssertThat(inventory.CountOf(Item("stone"))).IsEqual(250);
    }

    [TestCase]
    public void ImportIgnoresBrokenEntries()
    {
        Inventory inventory = new(TestContent.Items);
        inventory.Restore(InventoryState.Import(new() { ["slots"] = new Godot.Collections.Array { new Godot.Collections.Array { "stone", 0 }, new Godot.Collections.Array { "stone", -3 }, "garbage", new Godot.Collections.Array { "stone" }, new Godot.Collections.Array { 42, 5 } } }));
        AssertThat(inventory.CountOf(Item("stone"))).IsZero();
        inventory.Restore(InventoryState.Import(new() { ["slots"] = "garbage" }));
        AssertThat(Describe(inventory.GetSlot(0))).IsEqual(Empty);
    }

    [TestCase]
    public void ImportOldSaveGivesEmptyInventory()
    {
        Inventory inventory = InventoryWith(["stone x50"]);
        inventory.SelectedSlot = 4;
        inventory.Restore(InventoryState.Import(new()));
        AssertThat(Describe(inventory.GetSlot(0))).IsEqual(Empty);
        AssertThat(inventory.SelectedSlot).IsZero();
    }

    [TestCase]
    public void ImportClampsSelectedSlot()
    {
        Inventory inventory = new(TestContent.Items);
        inventory.Restore(InventoryState.Import(new() { ["selected_slot"] = 42 }));
        AssertThat(inventory.SelectedSlot).IsEqual(Inventory.HotbarSize - 1);
        inventory.Restore(InventoryState.Import(new() { ["selected_slot"] = "garbage" }));
        AssertThat(inventory.SelectedSlot).IsZero();
    }

    [TestCase]
    public void RevisionChangesOnEveryChange()
    {
        Inventory inventory = new(TestContent.Items);
        int revision = inventory.GetRevision();
        inventory.Add(Item("stone"), 10);
        AssertThat(inventory.GetRevision()).AppendFailureMessage("add").IsNotEqual(revision);
        revision = inventory.GetRevision();
        inventory.SelectedSlot = 3;
        AssertThat(inventory.GetRevision()).AppendFailureMessage("selection").IsNotEqual(revision);
        revision = inventory.GetRevision();
        inventory.ClickSlot(0, Left);
        AssertThat(inventory.GetRevision()).AppendFailureMessage("click").IsNotEqual(revision);
        revision = inventory.GetRevision();
        inventory.GetState();
        inventory.GetSlot(0);
        AssertThat(inventory.GetRevision()).AppendFailureMessage("reads").IsEqual(revision);
    }

    // Nothing held
    [TestCase(Empty, Empty, Left, Empty, Empty)]
    [TestCase(Empty, Empty, Right, Empty, Empty)]
    [TestCase(Empty, "stone x50", Left, "stone x50", Empty)]
    [TestCase(Empty, "stone x50", Right, "stone x25", "stone x25")]
    [TestCase(Empty, "stone x5", Right, "stone x3", "stone x2")]
    [TestCase(Empty, "stone x1", Right, "stone x1", Empty)]
    // Held, empty slot
    [TestCase("stone x30", Empty, Left, Empty, "stone x30")]
    [TestCase("stone x30", Empty, Right, "stone x29", "stone x1")]
    [TestCase("stone x1", Empty, Right, Empty, "stone x1")]
    // Same item
    [TestCase("stone x30", "stone x50", Left, Empty, "stone x80")]
    [TestCase("stone x30", "stone x90", Left, "stone x20", "stone x100")]
    [TestCase("stone x30", "stone x100", Left, "stone x30", "stone x100")]
    [TestCase("stone x30", "stone x50", Right, "stone x29", "stone x51")]
    [TestCase("stone x1", "stone x50", Right, Empty, "stone x51")]
    [TestCase("stone x30", "stone x100", Right, "stone x30", "stone x100")]
    // Other item swaps
    [TestCase("dirt x10", "stone x50", Left, "stone x50", "dirt x10")]
    [TestCase("dirt x10", "stone x50", Right, "stone x50", "dirt x10")]
    public void ClickSlot(string held, string slot, MouseButton button, string heldAfter, string slotAfter)
    {
        Inventory inventory = InventoryWith([slot]);
        inventory.SetHeld(Parse(held));
        inventory.ClickSlot(0, button);
        AssertThat(new string[] { Describe(inventory.GetHeld()), Describe(inventory.GetSlot(0)) })
            .AppendFailureMessage("[held, slot] after clicking")
            .ContainsExactly(heldAfter, slotAfter);
    }

    private Inventory InventoryWith(Godot.Collections.Array stacks)
    {
        Inventory inventory = new(TestContent.Items);
        foreach (string text in stacks)
        {
            ItemStack? stack = Parse(text);
            if (stack != null)
            {
                inventory.Add(stack.Item, stack.Count);
            }
        }
        return inventory;
    }

    [TestCase]
    public void RemovingTakesFromSeveralSlotsLastToFirst()
    {
        Inventory inventory = new(TestContent.Items);
        inventory.Add(Item("stone"), 250);
        inventory.Remove(Item("stone"), 120);
        AssertThat(DescribeSlots(inventory, 3)).ContainsExactly("stone x100", "stone x30", Empty);
    }

    [TestCase]
    public void RoomCountsStacksToTopUpAndEmptySlots()
    {
        Inventory inventory = new(TestContent.Items);
        inventory.Add(Item("dirt"), Item("dirt").MaxStack * (Inventory.SlotsCount - 1));
        inventory.Add(Item("stone"), 90);
        AssertThat(inventory.HasRoomFor(Item("stone"), 10)).IsTrue();
        AssertThat(inventory.HasRoomFor(Item("stone"), 11)).IsFalse();
        AssertThat(inventory.HasRoomFor(Item("log"), 1)).IsFalse();
    }

    private ItemDefinition Item(StringName id) => TestContent.Items.Get(id);

    private ItemStack? Parse(string text)
    {
        if (text == Empty)
            return null;
        string[] parts = text.Split(" x");
        return new ItemStack(Item(parts[0]), parts[1].ToInt());
    }

    private string Describe(ItemStack? stack)
    {
        if (stack == null)
            return Empty;
        return $"{stack.Item.Id} x{stack.Count}";
    }

    private List<string> DescribeSlots(Inventory inventory, int count)
    {
        List<string> descriptions = [];
        for (int index = 0; index < count; index++)
        {
            descriptions.Add(Describe(inventory.GetSlot(index)));
        }
        return descriptions;
    }
}
