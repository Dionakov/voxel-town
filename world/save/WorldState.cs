namespace VoxelTown;

/// <summary>
/// Everything that a save contains. A part is null if the save doesn't have it, and that system
/// then keeps its starting state.
/// </summary>
public sealed record WorldState(
    int TerrainSeed,
    WorldEdits Edits,
    PlayerState? Player = null,
    CameraState? Camera = null,
    TimeState? Time = null,
    InventoryState? Inventory = null,
    VillagersState? Villagers = null,
    GrowthState? Growth = null,
    TownState? Town = null,
    ProgressionState? Progression = null,
    DesignBookState? Designs = null,
    NewTownsState? NewTowns = null,
    MapMark? OldMap = null);
