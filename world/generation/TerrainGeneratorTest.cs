using GdUnit4;
using Godot;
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
        byte[] column = AddWater(false);
        AssertThat(GetBlock(column, BedHeight - 1)).IsEqual(BlockRegistry.StoneId);
        for (int y = BedHeight; y < Terrain.WaterLevel; y++)
        {
            AssertThat(GetBlock(column, y)).IsEqual(BlockRegistry.WaterId);
        }
        AssertThat(GetBlock(column, Terrain.WaterLevel)).IsEqual(BlockRegistry.AirId);
    }

    [TestCase]
    public void OnlyTheTopOfTheWaterFreezes()
    {
        byte[] column = AddWater(true);
        AssertThat(GetBlock(column, Terrain.WaterLevel - 1)).IsEqual(BlockRegistry.IceId);
        AssertThat(GetBlock(column, Terrain.WaterLevel - 2)).IsEqual(BlockRegistry.WaterId);
    }

    private static byte[] AddWater(bool isFrozen)
    {
        byte[] column = new byte[ChunkData.DataSize];
        TerrainGenerator.AddWater(column, 0, BedHeight, ChunkStartY, BlockRegistry.StoneId, isFrozen);
        return column;
    }

    private static int GetBlock(byte[] column, int y) => column[y - ChunkStartY + ChunkData.PadSize];
}
