using Godot;

namespace VoxelTown;

[Tool]
[GlobalClass]
public partial class SnowyTop : BiomeDefinition
{
    [Export]
    public int HeightThreshold { get; set; } = 85;
    private BlockType SnowBlock { get; set; } = GD.Load<BlockType>("res://blocks/data/snow.tres");

    public override BlockId[] GetColumn(int surfaceHeight, int chunkStartY, int blockX, int blockZ)
    {
        BlockId[] column = base.GetColumn(surfaceHeight, chunkStartY, blockX, blockZ);
        double wobbledThreshold = Rounding.Round(HeightThreshold + (Mathf.Sin((blockX + blockZ) / 100.0) * 3));
        if (surfaceHeight < wobbledThreshold)
            return column;
        int topBlockIndex = surfaceHeight - 1 - chunkStartY + ChunkData.PadSize;
        if (topBlockIndex is >= 0 and < ChunkData.DataSize)
        {
            column = [.. column];
            column[topBlockIndex] = SnowBlock.Id;
        }
        return column;
    }
}
