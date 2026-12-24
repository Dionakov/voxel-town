using Godot;

namespace VoxelTown;

/// <param name="Name">The picture's file name without extension. Saves use it, so don't rename the files.</param>
/// <param name="Material">Shared by all the villagers who wear this skin.</param>
public sealed record VillagerSkin(string Name, Material Material);
