using Godot;

namespace VoxelTown;

/// <summary>What VillagerLook shows for an Outfit.</summary>
/// <param name="Hat">Null for no hat.</param>
public sealed record OutfitParts(Material Head, Material Top, Material Trousers, Mesh? Hat);
