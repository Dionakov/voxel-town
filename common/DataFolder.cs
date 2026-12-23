using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Loads the resources of a data/ folder.</summary>
public static class DataFolder
{
    private const string Extension = ".tres";

    /// <summary>In file name order.</summary>
    public static IReadOnlyList<T> Load<T>(string folder) where T : Resource => ResourceLoader.ListDirectory(folder)
        .Where(file => file.EndsWith(Extension))
        .Order(StringComparer.Ordinal)
        .Select(file => GD.Load<T>(folder.PathJoin(file)))
        .ToList();
}
