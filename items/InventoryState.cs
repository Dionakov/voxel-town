using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// What a save keeps about the inventory, exactly as saved: an item may not exist anymore, and a count may
/// be too high. Inventory.Restore() applies the rules.
/// </summary>
/// <param name="Slots">Null for an empty slot.</param>
/// <param name="Held">The stack held by the mouse cursor. Null if there is none.</param>
public sealed record InventoryState(IReadOnlyList<SavedStack?> Slots, SavedStack? Held, int SelectedSlot)
{
    public Godot.Collections.Dictionary Export() => new()
    {
        ["selected_slot"] = SelectedSlot,
        ["slots"] = new Godot.Collections.Array(Slots.Select(SavedStack.Export)),
        ["held"] = SavedStack.Export(Held),
    };

    /// <summary>Slots that can't be read are loaded as empty.</summary>
    public static InventoryState Import(Godot.Collections.Dictionary data)
    {
        Variant selectedSlot = data.GetValueOrDefault("selected_slot");
        return new InventoryState(
            ImportSlots(data),
            SavedStack.Import(data.GetValueOrDefault("held")),
            selectedSlot.IsNumber() ? (int)selectedSlot : 0);
    }

    private static IReadOnlyList<SavedStack?> ImportSlots(Godot.Collections.Dictionary data)
    {
        Variant slots = data.GetValueOrDefault("slots", new Godot.Collections.Array());
        if (slots.VariantType != Variant.Type.Array)
        {
            GD.PushWarning("Inventory: saved slots aren't a list, loaded an empty inventory");
            return [];
        }
        return slots.AsGodotArray().Select(SavedStack.Import).ToList();
    }
}
