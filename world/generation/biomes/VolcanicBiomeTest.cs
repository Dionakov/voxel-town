using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public partial class VolcanicBiomeTest
{
    public const int SurfaceHeight = 90;
    public const int ChunkStartY = 80;

    [TestCase]
    public void MagmaShowsOnlyInsideACrack()
    {
        AssertThat(GetTopBlock(0.0)).IsSame(BlockRegistry.GetByKey("basalt"));
        AssertThat(GetTopBlock(double.PositiveInfinity)).IsSame(BlockRegistry.GetByKey("magma"));
    }

    private static BlockType GetTopBlock(double crackWidth)
    {
        VolcanicBiome biome = new();
        biome.SurfaceBlock = BlockRegistry.GetByKey("basalt");
        biome.BelowBlock = BlockRegistry.GetByKey("basalt");
        biome.MagmaBlock = BlockRegistry.GetByKey("magma");
        biome.CrackNoise = new FastNoiseLite();
        biome.CrackWidth = crackWidth;
        biome.BuildColumnTemplates();
        BlockId[] column = biome.GetColumn(SurfaceHeight, ChunkStartY, 5, 5);
        return BlockRegistry.GetType(column[SurfaceHeight - 1 - ChunkStartY + ChunkData.PadSize]);
    }
}
