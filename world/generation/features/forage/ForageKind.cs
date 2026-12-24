using Godot;

namespace VoxelTown;

/// <summary>A kind of small plant or object that covers the ground in patches, on top of the biome's surface block.</summary>
[Tool]
[GlobalClass]
public partial class ForageKind : Resource
{
    [Export]
    public BlockType Block { get; set; } = null!;
    /// <summary>Names of the biomes where a patch can have its center.</summary>
    [Export]
    public string[] Biomes { get; set; } = [];
    /// <summary>Chance that a forage cell in those biomes holds a patch, 0..1.</summary>
    [Export(PropertyHint.Range, "0.0,1.0")]
    public double PatchChance { get; set; } = 0.1;
    [Export(PropertyHint.Range, "1,8")]
    public int PatchRadius { get; set; } = 5;
    /// <summary>How much of the patch is covered at its center, 0..1. It thins out towards the edge.</summary>
    [Export(PropertyHint.Range, "0.0,1.0")]
    public double Density { get; set; } = 0.6;
}
