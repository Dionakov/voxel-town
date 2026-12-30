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
    /// <summary>How much each hit with it hurts. 0 for an item that isn't a weapon.</summary>
    [Export]
    public double Damage { get; set; }
    /// <summary>How many points of food it gives when eaten, out of 100. 0 for an item that can't be eaten.</summary>
    [Export]
    public double Food { get; set; }
    /// <summary>How many more items a villager can carry with this cart. 0 for an item that isn't a cart.</summary>
    [Export]
    public int CartCapacity { get; set; }
    [Export]
    public Mesh? Mesh { get; set; }

    /// <summary>
    /// Whether the item is drawn as its block, in the hand and in the bag. Seeds place a block too,
    /// but have a picture of their own.
    /// </summary>
    public bool LooksLikeBlock => Block != null && Block.Shape != BlockShape.Cross;
}
