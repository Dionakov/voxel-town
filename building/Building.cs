using Godot;

namespace VoxelTown;

/// <summary>A building that follows the rules of its type.</summary>
/// <param name="Position">Of its special block.</param>
public sealed record Building(BuildingType Type, Vector3I Position, Room Room);
