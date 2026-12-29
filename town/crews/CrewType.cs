using Godot;

namespace VoxelTown;

/// <summary>
/// A kind of crew: people who share a few related jobs, such as all the jobs from growing wheat to baking bread.
/// </summary>
[Tool]
[GlobalClass]
public partial class CrewType : Resource
{
    [Export]
    public string Name { get; set; } = null!;
    /// <summary>The names of the jobs, the most useful one first.</summary>
    [Export]
    public string[] Jobs { get; set; } = [];

    /// <summary>The color of its people on the map.</summary>
    [Export]
    public Color Color { get; set; } = Colors.White;

    /// <summary>The file name without extension. Saves use it, so don't rename the files.</summary>
    public string Id => ResourcePath.GetFile().GetBaseName();
}
