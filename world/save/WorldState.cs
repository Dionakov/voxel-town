using System.Text.Json.Serialization;

namespace VoxelTown;

/// <summary>Everything that a save contains.</summary>
/// <param name="OldMap">Null if the player isn't following an old map.</param>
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
    NewTownsState NewTowns,
    MapMark? OldMap)
{
    /// <summary>They have their own file, because there can be many of them.</summary>
    [JsonIgnore]
    public WorldEdits Edits { get; init; } = WorldEdits.None;
}
