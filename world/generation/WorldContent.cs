using System.Collections.Generic;

namespace VoxelTown;

/// <summary>Everything that the terrain generator can put in a world, loaded from the data files.</summary>
public record WorldContent(
    BiomeCatalog Biomes,
    IReadOnlyList<Landmark> Landmarks,
    IReadOnlyList<ForageKind> ForageKinds)
{
    private const string DataDir = "res://world/generation/";

    public static WorldContent Load()
    {
        // The data files point to blocks, which get their ids from the registry.
        BlockRegistry.EnsureLoaded();
        // Keep the order of the file names, because it decides what a random roll selects.
        return new WorldContent(
            new BiomeCatalog(DataFolder.Load<BiomeDefinition>(DataDir + "biomes/data")),
            DataFolder.Load<Landmark>(DataDir + "landmarks/data"),
            DataFolder.Load<ForageKind>(DataDir + "features/forage/data"));
    }
}
