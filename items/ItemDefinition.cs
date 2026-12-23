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
    /// <summary>A cart: how many more items somebody with it carries. 0 for everything else.</summary>
    [Export]
    public int CartCapacity { get; set; }
    /// <summary>At a Trade Spot.</summary>
    [Export]
    public bool CanBeSold { get; set; }
    /// <summary>In Toxels, before any sale lowers it.</summary>
    [Export]
    public int Price { get; set; }
    /// <summary>How much of the full price each sale takes off, from 0 to 1: more for what people need less of.</summary>
    [Export]
    public double PriceDrop { get; set; } = 0.01;
    [Export]
    public Mesh? Mesh { get; set; }

    /// <summary>Shown as its block, in the hand and in the bag. Seeds place a block too, but look like seeds.</summary>
    public bool LooksLikeBlock => Block != null && Block.Shape != BlockShape.Cross;
}
