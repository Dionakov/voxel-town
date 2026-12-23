using Godot;

namespace VoxelTown;

/// <summary>What sets a villager apart, and what it costs to hire one.</summary>
[Tool]
[GlobalClass]
public partial class Trait : Resource
{
    [Export]
    public string Name { get; set; } = null!;
    [Export]
    public string Description { get; set; } = "";
    [Export]
    public TraitKind Kind { get; set; }
    /// <summary>In Toxels.</summary>
    [Export]
    public int Cost { get; set; } = 1000;
    /// <summary>1 is ordinary, 2 twice as fast.</summary>
    [Export]
    public double WalkSpeedRatio { get; set; } = 1.0;
    [Export]
    public double WorkSpeedRatio { get; set; } = 1.0;
    /// <summary>In items.</summary>
    [Export]
    public int CarryCapacity { get; set; } = 8;

    /// <summary>The file name without extension. Saves use it, so don't rename the files.</summary>
    public string Id => ResourcePath.GetFile().GetBaseName();
}

public enum TraitKind
{
    Ordinary,
    Drawback,
    Talent,
}
