using Godot;

namespace VoxelTown;

/// <summary>A place that the player can go back to.</summary>
public sealed record Place(string Name, Vector3I Position);
