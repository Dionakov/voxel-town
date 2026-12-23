using Godot;

namespace VoxelTown;

/// <summary>Kind: null when nothing grows there.</summary>
public record ForagePatch(ForageKind Kind, Vector2I Center);
