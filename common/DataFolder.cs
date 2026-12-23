using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Loads the resources of a data/ folder.</summary>
public static class DataFolder
{
    private const string Extension = ".tres";

    // Kept for good: loading a file again while the garbage collector lets go of it sometimes gives null.
    private static readonly Dictionary<string, IReadOnlyList<Resource>> Loaded = [];

    /// <summary>In file name order.</summary>
    public static IReadOnlyList<T> Load<T>(string folder) where T : Resource
    {
        if (!Loaded.TryGetValue(folder, out IReadOnlyList<Resource>? resources))
        {
            resources = ReadFiles<T>(folder);
            Loaded[folder] = resources;
        }
        return (IReadOnlyList<T>)resources;
    }

    private static List<T> ReadFiles<T>(string folder) where T : Resource => ResourceLoader.ListDirectory(folder)
        .Where(file => file.EndsWith(Extension))
        .Order(StringComparer.Ordinal)
        .Select(file => GD.Load<T>(folder.PathJoin(file)))
        .ToList();
}
