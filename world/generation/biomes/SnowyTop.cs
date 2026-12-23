using Godot;

namespace VoxelTown;

[Tool]
[GlobalClass]
public partial class SnowyTop : BiomeDefinition
{
    [Export]
    public int HeightThreshold { get; set; } = 85;
    public BlockType SnowBlock { get; set; } = GD.Load<BlockType>("res://blocks/data/snow.tres");

    public override byte[] GetColumn(int surfaceHeight, int chunkStartY, int blockX, int blockZ)
    {
        byte[] column = base.GetColumn(surfaceHeight, chunkStartY, blockX, blockZ);
        double wobbledThreshold = Rounding.Round(HeightThreshold + (Mathf.Sin((blockX + blockZ) / 100.0) * 3));
        if (surfaceHeight < wobbledThreshold)
            return column;
        int topBlockIndex = surfaceHeight - 1 - chunkStartY + ChunkData.PadSize;
        if (topBlockIndex >= 0 && topBlockIndex < ChunkData.DataSize)
        {
            column = [.. column];
            column[topBlockIndex] = (byte)SnowBlock.Id;
        }
        return column;
    }
}
