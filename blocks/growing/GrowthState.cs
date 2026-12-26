using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>What a save keeps about growing plants.</summary>
public sealed record GrowthState(IReadOnlyDictionary<Vector3I, double> SecondsLeft);
