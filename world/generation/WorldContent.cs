using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>What the terrain generator puts in a world, from the data files.</summary>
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
        return new WorldContent(
            new BiomeCatalog(LoadAll<BiomeDefinition>("biomes/data")),
            LoadAll<Landmark>("landmarks/data"),
            LoadAll<ForageKind>("features/forage/data"));
    }

    /// <summary>In file name order: the order decides which one a random roll picks.</summary>
    private static List<T> LoadAll<T>(string folder) where T : Resource =>
        ResourceLoader.ListDirectory(DataDir + folder)
            .Where(file => file.EndsWith(".tres"))
            .Order(System.StringComparer.Ordinal)
            .Select(file => GD.Load<T>($"{DataDir}{folder}/{file}"))
            .ToList();
}
