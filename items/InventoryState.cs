using System.Collections.Generic;

namespace VoxelTown;

/// <summary>
/// What a save keeps about the inventory, exactly as saved: an item may not exist anymore, and a count may
/// be too high. Inventory.Restore() applies the rules.
/// </summary>
/// <param name="Slots">Null for an empty slot.</param>
/// <param name="Held">The stack held by the mouse cursor. Null if there is none.</param>
public sealed record InventoryState(IReadOnlyList<SavedStack?> Slots, SavedStack? Held, int SelectedSlot);
