using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>Dark rock split by long cracks of magma.</summary>
[Tool]
[GlobalClass]
public partial class VolcanicBiome : BiomeDefinition
{
    [Export]
    public BlockType MagmaBlock { get; set; } = null!;
    /// <summary>A larger value gives wider cracks. The cracks follow the lines where a noise crosses 0.</summary>
    [Export(PropertyHint.Range, "0.0,0.3")]
    public double CrackWidth { get; set; } = 0.05;
    [Export]
    public FastNoiseLite CrackNoise { get; set; } = null!;

    private IReadOnlyList<BlockId[]> _magmaColumnTemplates = [];

    public override void BuildColumnTemplates()
    {
        base.BuildColumnTemplates();
        _magmaColumnTemplates = BuildColumnTemplatesWith(MagmaBlock.Id, MagmaBlock.Id);
    }

    protected override IReadOnlyList<BlockId[]> GetColumnTemplates(int _surfaceHeight, int blockX, int blockZ) =>
        Mathf.Abs((double)CrackNoise.GetNoise2D(blockX, blockZ)) < CrackWidth ? _magmaColumnTemplates : ColumnTemplates;
}
