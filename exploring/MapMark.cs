using Godot;

namespace VoxelTown;

/// <summary>The place that an old map leads to.</summary>
/// <param name="Name">The name of the ruin.</param>
/// <param name="Chest">The position of the old chest in that ruin.</param>
public sealed record MapMark(string Name, Vector3I Chest);
