using Godot;

namespace VoxelTown;

/// <summary>
/// The rules that make a room a certain type of building, such as a home or a mill. The rules that all types
/// share are in BuildingInspector.
/// </summary>
[Tool]
[GlobalClass]
public partial class BuildingType : Resource
{
    [Export]
    public string Name { get; set; } = null!;
    /// <summary>The key of the special block, which gives a room this type.</summary>
    [Export]
    public StringName SpecialBlock { get; set; } = null!;
    /// <summary>The keys of the other blocks that the room must contain.</summary>
    [Export]
    public StringName[] NeededBlocks { get; set; } = [];
    /// <summary>The keys of the blocks that make the building comfortable. It is valid without them.</summary>
    [Export]
    public StringName[] ComfortBlocks { get; set; } = [];
    /// <summary>The text shown under the name.</summary>
    [Export(PropertyHint.MultilineText)]
    public string Description { get; set; } = "";
}
