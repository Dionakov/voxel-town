using Godot;

namespace VoxelTown;

/// <summary>
/// The rules that make a place a certain type of building, such as a home or a mill.
/// </summary>
[Tool]
[GlobalClass]
public partial class BuildingType : Resource
{
    [Export]
    public string Name { get; set; } = null!;
    /// <summary>The key of the special block, which makes a building of this type.</summary>
    [Export]
    public StringName SpecialBlock { get; set; } = null!;
    /// <summary>Whether it only counts in a closed room with a floor. If not, it can also stand outside.</summary>
    [Export]
    public bool NeedsRoom { get; set; }
    /// <summary>The keys of the other blocks that the building must have. They are in the room, or near the special block if it needs no room.</summary>
    [Export]
    public StringName[] NeededBlocks { get; set; } = [];
    /// <summary>Only for homes: the levels, starting with the lowest one, which needs nothing more than a valid home.</summary>
    [Export]
    public HomeLevel[] HomeLevels { get; set; } = [];
    /// <summary>The text shown under the name.</summary>
    [Export(PropertyHint.MultilineText)]
    public string Description { get; set; } = "";
}
