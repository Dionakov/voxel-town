using Godot;

namespace VoxelTown;

/// <summary>What a home needs to be more than the level below it.</summary>
[Tool]
[GlobalClass]
public partial class HomeLevel : Resource
{
    /// <summary>The place of the comfortable home in the levels of a home.</summary>
    public const int Comfortable = 2;

    [Export]
    public string Name { get; set; } = null!;
    /// <summary>How many blocks of floor the room needs for each of its beds.</summary>
    [Export]
    public int FloorPerBed { get; set; }
    /// <summary>Whether only one person can sleep in the room.</summary>
    [Export]
    public bool IsPrivate { get; set; }
    /// <summary>The keys of the blocks that the room must have, besides those that any home needs.</summary>
    [Export]
    public StringName[] NeededBlocks { get; set; } = [];
}
