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
}

public enum ToolKind
{
    None,
    Pickaxe,
    Axe,
    Hammer,
    // ReSharper disable once UnusedMember.Global : the .tres file of the hoe has it.
    Hoe,
}
