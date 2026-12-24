using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>Colored rock layers that run level across the whole biome, cut into terraces.</summary>
[Tool]
[GlobalClass]
public partial class StrataBiome : BiomeDefinition
{
    public const int LowestStratum = 64;
    /// <summary>
    /// A constant here instead of using World.WorldHeight, because the biomes load while World itself is loading.
    /// </summary>
    private const int HighestStratum = 160;
    /// <summary>The layers from LowestStratum upwards. The list repeats when it ends.</summary>
    public static readonly StringName[] Strata = [
        "red_rock", "red_rock", "terracotta", "red_rock", "red_rock", "red_rock", "terracotta",
        "terracotta", "limestone_block", "terracotta", "red_rock", "red_rock", "terracotta",
    ];

    /// <summary>The height of one terrace, in blocks.</summary>
    [Export]
    public int StepHeight { get; set; } = 6;
    /// <summary>The share of each terrace's height that is a cliff. The rest is a gentle slope.</summary>
    [Export(PropertyHint.Range, "0.0,1.0")]
    public double CliffRatio { get; set; } = 0.75;

    /// <summary>The block id of the rock at each y of the world.</summary>
    private List<BlockId> _rockByY = [];

    public override void BuildColumnTemplates()
    {
        base.BuildColumnTemplates();
        _rockByY = [];
        for (int y = 0; y < HighestStratum + 1; y++)
        {
            bool isStratum = y >= LowestStratum;
            _rockByY.Add(isStratum ? BlockRegistry.GetByKey(Strata[(y - LowestStratum) % Strata.Length]).Id : BlockId.Stone);
        }
    }

    public override double GetHeight(double rawHeightNoise, double atLandform)
    {
        double height = base.GetHeight(rawHeightNoise, atLandform);
        double terrace = Mathf.Floor(height / StepHeight);
        // 0 at the foot of the terrace, 1 where the next one begins.
        double progress = height / StepHeight - terrace;
        double slope = progress * (1.0 - CliffRatio);
        double cliff = progress > 0.5 ? CliffRatio : 0.0;
        return (terrace + slope + cliff) * StepHeight;
    }

    public override int GetLowestNonStone(int surfaceHeight) =>
        Mathf.Min(LowestStratum, base.GetLowestNonStone(surfaceHeight));

    public override BlockId[] GetColumn(int surfaceHeight, int chunkStartY, int blockX, int blockZ)
    {
        BlockId[] column = base.GetColumn(surfaceHeight, chunkStartY, blockX, blockZ);
        int firstY = Mathf.Max(LowestStratum, chunkStartY - ChunkData.PadSize);
        int lastY = Mathf.Min(surfaceHeight - 1 - BelowBlockLayers, chunkStartY + ChunkData.ChunkSize);
        if (firstY > lastY)
            return column;
        column = [.. column];
        for (int y = firstY; y < lastY + 1; y++)
        {
            column[y - chunkStartY + ChunkData.PadSize] = _rockByY[y];
        }
        return column;
    }
}
