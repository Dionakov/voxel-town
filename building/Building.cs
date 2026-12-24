using Godot;

namespace VoxelTown;

/// <summary>A building that follows the rules of its type.</summary>
/// <param name="Position">The position of the special block, which decides the type of the building.</param>
public sealed record Building(BuildingType Type, Vector3I Position, Room Room);
