using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>The game's real data files, loaded once for all the tests.</summary>
public static class TestContent
{
    public static WorldContent World { get; } = WorldContent.Load();

    public static ItemCatalog Items { get; } = ItemCatalog.Load();

    private static readonly List<Resource> Kept = [];

    /// <summary>For the resources that a test makes: Godot sometimes crashes when the garbage collector lets go of one.</summary>
    public static T Keep<T>(T resource) where T : Resource
    {
        Kept.Add(resource);
        return resource;
    }
}
