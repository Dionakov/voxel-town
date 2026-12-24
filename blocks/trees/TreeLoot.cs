using Godot;

namespace VoxelTown;

/// <summary>
/// What a whole tree gives when it is felled, besides its logs. The type of its leaves decides which loot it is.
/// </summary>
[Tool]
[GlobalClass]
public partial class TreeLoot : Resource
{
    [Export]
    public Drop[] Drops { get; set; } = [];
}
