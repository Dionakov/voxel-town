namespace VoxelTown;

/// <summary>Everything a save keeps. A part is null when the save doesn't have it: that system stays as it started.</summary>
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
