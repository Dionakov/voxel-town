using Godot;

namespace VoxelTown;

[Tool]
[GlobalClass]
public partial class TreeSpecies : Resource
{
    [Export]
    public BlockType LogBlock { get; set; } = null!;
    /// <summary>Null for boulders and fallen trunks, which have no leaves.</summary>
    [Export]
    public BlockType? LeavesBlock { get; set; }
    [Export]
    public CanopyShape Canopy { get; set; }
    [Export]
    public int MinTrunkHeight { get; set; } = 4;
    [Export]
    public int MaxTrunkHeight { get; set; } = 6;
}

public enum CanopyShape
{
    // Two wide leaf layers and a small one on top.
    Round,
    // Rings that shrink towards a pointed top, almost down to the ground.
    Cone,
    // A tall narrow column of leaves.
    Column,
    // One wide flat layer and a smaller one on top.
    Flat,
    // A bare trunk, such as a cactus.
    None,
    // Two very wide layers on a tall trunk, with strands of leaves hanging from them.
    Hanging,
    // No trunk: a lump of log_block half sunk in the ground, wider with the trunk height.
    Boulder,
    // No leaves: the trunk lies on the ground.
    Fallen,
}
