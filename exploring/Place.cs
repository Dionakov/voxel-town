using Godot;

namespace VoxelTown;

/// <summary>Somewhere to go back to.</summary>
public sealed record Place(string Name, Vector3I Position);
