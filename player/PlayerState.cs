using Godot;

namespace VoxelTown;

/// <summary>What a save keeps about the player.</summary>
public sealed record PlayerState(Vector3 Position, bool IsFlyMode, double Food);
