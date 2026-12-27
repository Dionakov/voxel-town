using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>What a save keeps about the chests: their contents, by position.</summary>
public sealed record ChestsState(IReadOnlyDictionary<Vector3I, IReadOnlyList<SavedStack>> Contents);
