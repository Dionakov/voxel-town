using Godot;

namespace VoxelTown;

/// <summary>What makes a villager different from the others.</summary>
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
    /// <summary>1 is ordinary, 2 twice as fast.</summary>
    [Export]
    public double WalkSpeedRatio { get; set; } = 1.0;
    [Export]
    public double WorkSpeedRatio { get; set; } = 1.0;
    [Export]
    public double HungerSpeedRatio { get; set; } = 1.0;
    /// <summary>How many items the villager can carry without a cart.</summary>
    [Export]
    public int CarryCapacity { get; set; } = 8;
    /// <summary>How fast the people who work near this villager earn their stars. 1 is the normal speed.</summary>
    [Export]
    public double LessonRatio { get; set; } = 1.0;
    /// <summary>Whether the map shows the ruins around the player once this villager lives in the town.</summary>
    [Export]
    public bool KnowsFarPlaces { get; set; }

    /// <summary>The file name without extension. Saves use it, so don't rename the files.</summary>
    public string Id => ResourcePath.GetFile().GetBaseName();
}

public enum TraitKind
{
    Ordinary,
    Drawback,
    Talent,
    // Only for people that the player finds far away. Newcomers never have it.
    Settler,
}
