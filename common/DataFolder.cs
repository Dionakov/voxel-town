using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Loads all the resources of a data/ folder.</summary>
public static class DataFolder
{
    private const string Extension = ".tres";

    // The resources are never released: loading a file again while the garbage collector is
    // releasing it sometimes returns null.
    private static readonly Dictionary<string, IReadOnlyList<Resource>> Loaded = [];

    /// <summary>The resources are in the order of their file names.</summary>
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
