using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>What a save keeps about the minecarts.</summary>
/// <param name="Loads">What each minecart carries, by the position of its block.</param>
public sealed record MinecartsState(int CarriedCount, IReadOnlyDictionary<Vector3I, IReadOnlyList<SavedStack>> Loads);
