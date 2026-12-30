using Godot;

namespace VoxelTown;

/// <summary>What a save keeps about one villager.</summary>
/// <param name="WalkedDistanceTotal">How many meters the villager has walked since they came.</param>
/// <param name="Destination">Where the villager is walking to. Null if they stand still.</param>
/// <param name="Person">Null for a new villager whose name, trait and skin are still to be chosen.</param>
/// <param name="Bed">The position of their bed. Null for a villager without a home.</param>
/// <param name="Worker">Null for a new villager.</param>
/// <param name="IsPinned">Whether the player follows them in the corner of the screen.</param>
public readonly record struct VillagerState(
    Vector3I Cell,
    Vector3I StrollCenter,
    double WalkedDistanceTotal,
    Vector3I? Destination = null,
    Person? Person = null,
    Vector3I? Bed = null,
    WorkerState? Worker = null,
    bool IsPinned = false);
