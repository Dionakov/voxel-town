using Godot;

namespace VoxelTown;

/// <summary>What makes a room a home, a mill... The rules that every building shares are in BuildingInspector.</summary>
[Tool]
[GlobalClass]
public partial class BuildingType : Resource
{
    [Export]
    public string Name { get; set; } = null!;
    /// <summary>The key of the block that makes the room this type of building.</summary>
    [Export]
    public StringName SpecialBlock { get; set; } = null!;
    /// <summary>The keys of the other blocks the room must have.</summary>
    [Export]
    public StringName[] NeededBlocks { get; set; } = [];
    /// <summary>The keys of the blocks that make the building comfortable. It works without them.</summary>
    [Export]
    public StringName[] ComfortBlocks { get; set; } = [];
    /// <summary>Shown under the name.</summary>
    [Export(PropertyHint.MultilineText)]
    public string Description { get; set; } = "";
}
