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
    /// <summary>Points it gives to who eats it, out of 100. 0 for what can't be eaten.</summary>
    [Export]
    public double Food { get; set; }
    [Export]
    public Mesh? Mesh { get; set; }

    /// <summary>Shown as its block, in the hand and in the bag. Seeds place a block too, but look like seeds.</summary>
    public bool LooksLikeBlock => Block != null && Block.Shape != BlockShape.Cross;
}
