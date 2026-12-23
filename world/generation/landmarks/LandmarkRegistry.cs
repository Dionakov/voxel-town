using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

public static class LandmarkRegistry
{
    public static string BaseDir { get; set; } = "res://world/generation/landmarks/data";

    public static List<Landmark> Landmarks { get; set; } = [];

    static LandmarkRegistry()
    {
        BlockRegistry.EnsureLoaded();
        Landmarks = [];
        List<string> files = ResourceLoader.ListDirectory(BaseDir).Where(file => file.EndsWith(".tres")).ToList();
        files.Sort();
        Landmarks = files.Select(file => GD.Load<Landmark>(BaseDir.PathJoin(file))).ToList();
    }
}
