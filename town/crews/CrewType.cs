using Godot;

namespace VoxelTown;

/// <summary>People who share a few jobs that go together, such as everything from the wheat to the bread.</summary>
[Tool]
[GlobalClass]
public partial class CrewType : Resource
{
    [Export]
    public string Name { get; set; } = null!;
    /// <summary>Names of jobs, the most useful one first.</summary>
    [Export]
    public string[] Jobs { get; set; } = [];

    /// <summary>The file name without extension. Saves use it, so don't rename the files.</summary>
    public string Id => ResourcePath.GetFile().GetBaseName();
}
