using System.Collections.Generic;
using System.Text.Json.Serialization;
using Godot;

namespace VoxelTown;

/// <summary>Everything that a save contains.</summary>
/// <param name="OldMap">Null if the player isn't following an old map.</param>
/// <param name="HasPeacefulNights">Whether nothing comes to steal at night. False in worlds from before raccoons existed.</param>
/// <param name="Settlers">Null in worlds from before settlers existed.</param>
/// <param name="FoundNodes">The key of the block of each resource node on the map, by position.</param>
public sealed record WorldState(
    int TerrainSeed,
    PlayerState Player,
    CameraState Camera,
    TimeState Time,
    InventoryState Inventory,
    VillagersState Villagers,
    GrowthState Growth,
    TownState Town,
    ProgressionState Progression,
    DesignBookState Designs,
    MapMark? OldMap,
    IReadOnlyDictionary<Vector3I, string> FoundNodes,
    bool HasPeacefulNights = false,
    SettlersState? Settlers = null)
{
    /// <summary>Edits are stored in binary in their own file to save disk space.</summary>
    [JsonIgnore]
    public WorldEdits Edits { get; init; } = WorldEdits.None;
}
