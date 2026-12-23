using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public partial class TerrainGeneratorTest
{
    public const int BedHeight = Terrain.WaterLevel - 3;
    public const int ChunkStartY = Terrain.WaterLevel - 8;

    [TestCase]
    public void WaterLiesBetweenTheBedAndTheWaterLevel()
    {
        BlockId[] column = AddWater(false);
        AssertThat(GetBlock(column, BedHeight - 1)).IsEqual(BlockId.Stone);
        for (int y = BedHeight; y < Terrain.WaterLevel; y++)
        {
            AssertThat(GetBlock(column, y)).IsEqual(BlockId.Water);
        }
        AssertThat(GetBlock(column, Terrain.WaterLevel)).IsEqual(BlockId.Air);
    }

    [TestCase]
    public void OnlyTheTopOfTheWaterFreezes()
    {
        BlockId[] column = AddWater(true);
        AssertThat(GetBlock(column, Terrain.WaterLevel - 1)).IsEqual(BlockId.Ice);
        AssertThat(GetBlock(column, Terrain.WaterLevel - 2)).IsEqual(BlockId.Water);
    }

    private static BlockId[] AddWater(bool isFrozen)
    {
        BlockId[] column = new BlockId[ChunkData.DataSize];
        TerrainGenerator.AddWater(column, 0, BedHeight, ChunkStartY, BlockId.Stone, isFrozen);
        return column;
    }

    private static BlockId GetBlock(BlockId[] column, int y) => column[y - ChunkStartY + ChunkData.PadSize];
}
