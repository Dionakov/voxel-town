using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>The game's real data files, loaded once for all the tests.</summary>
public static class TestContent
{
    public static WorldContent World { get; } = WorldContent.Load();

    public static ItemCatalog Items { get; } = ItemCatalog.Load();

    // ReSharper disable once CollectionNeverQueried.Local
    private static readonly List<Resource> Kept = [];

    /// <summary>
    /// Keeps a resource made by a test until the end, because Godot sometimes crashes when the
    /// garbage collector releases one.
    /// </summary>
    public static T Keep<T>(T resource) where T : Resource
    {
        Kept.Add(resource);
        return resource;
    }
}
