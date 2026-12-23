using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>Grass on the slopes, bare stone above RockHeightThreshold, snow on the tops.</summary>
[Tool]
[GlobalClass]
public partial class MountainBiome : SnowyTop
{
    [Export]
    public int RockHeightThreshold { get; set; } = 96;

    private IReadOnlyList<BlockId[]> _rockColumnTemplates = [];

    public override void BuildColumnTemplates()
    {
        base.BuildColumnTemplates();
        _rockColumnTemplates = BuildColumnTemplatesWith(BlockId.Stone, BlockId.Stone);
    }

    public override bool AllowsTreeAt(int surfaceHeight) => surfaceHeight < RockHeightThreshold - 4;

    protected override IReadOnlyList<BlockId[]> GetColumnTemplates(int surfaceHeight, int blockX, int blockZ)
    {
        double wobbledThreshold = Rounding.Round(RockHeightThreshold + Mathf.Sin((blockX - blockZ) / 70.0) * 4);
        return surfaceHeight >= wobbledThreshold ? _rockColumnTemplates : ColumnTemplates;
    }
}
