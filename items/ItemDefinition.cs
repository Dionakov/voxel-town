using Godot;

namespace VoxelTown;

[Tool]
[GlobalClass]
public partial class ItemDefinition : Resource
{
    [Export]
    public StringName Id { get; set; } = null!;
    [Export]
    public string DisplayName { get; set; } = null!;
    [Export]
    public Texture2D? Icon { get; set; }
    [Export]
    public int MaxStack { get; set; } = 100;
    [Export]
    public BlockType? Block { get; set; }
    [Export]
    public ToolStats? Tool { get; set; }
    [Export]
    public Mesh? Mesh { get; set; }
}
