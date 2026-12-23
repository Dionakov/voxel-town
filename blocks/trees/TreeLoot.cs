using Godot;

namespace VoxelTown;

/// <summary>What a whole felled tree gives besides its logs. Its leaves say which one it is.</summary>
[Tool]
[GlobalClass]
public partial class TreeLoot : Resource
{
    [Export]
    public Drop[] Drops { get; set; } = [];
}
