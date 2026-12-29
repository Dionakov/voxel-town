using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>What a save keeps about the chests: their contents, by position.</summary>
/// <param name="AcceptedKinds">The ids of the items that villagers bring, only for the chests that don't accept everything.</param>
public sealed record ChestsState(
    IReadOnlyDictionary<Vector3I, IReadOnlyList<SavedStack>> Contents,
    IReadOnlyDictionary<Vector3I, IReadOnlyList<string>> AcceptedKinds);
