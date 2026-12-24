using Godot;

namespace VoxelTown;

/// <summary>What a ModelBox describes, as a plain value to compute with.</summary>
public readonly record struct BoxShape(Vector3 From, Vector3 To, int TextureLayer, bool Glows);
