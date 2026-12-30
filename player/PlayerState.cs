using Godot;

namespace VoxelTown;

/// <summary>What a save keeps about the player.</summary>
/// <param name="Health">Null in worlds from before raccoons could be fought.</param>
public sealed record PlayerState(Vector3 Position, bool IsFlyMode, double Food, HealthState? Health = null);
