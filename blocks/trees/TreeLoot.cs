using Godot;

namespace VoxelTown;

/// <summary>
/// What a whole tree gives. The type of its leaves decides which loot it is.
/// </summary>
[Tool]
[GlobalClass]
public partial class TreeLoot : Resource
{
    /// <summary>What it gives when it is felled, besides its logs.</summary>
    [Export]
    public Drop[] Drops { get; set; } = [];
    /// <summary>What it gives when the player shakes it with ripe fruit on it, however many leaves are ripe.</summary>
    [Export]
    public Drop[] ShakeDrops { get; set; } = [];
}
