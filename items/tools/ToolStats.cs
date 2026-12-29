using Godot;

namespace VoxelTown;

[Tool]
[GlobalClass]
public partial class ToolStats : Resource
{
    [Export]
    public ToolKind Kind { get; set; }
    [Export]
    public double Speed { get; set; }
    /// <summary>Whether it is one of the stone tools that the first villagers start with.</summary>
    [Export]
    public bool IsBasic { get; set; }
}

public enum ToolKind
{
    None,
    Pickaxe,
    Axe,
    Hammer,
    // ReSharper disable once UnusedMember.Global : the .tres file of the hoe has it.
    Hoe,
    Shovel,
}
