using GdUnit4;
using Godot;
using Godot.Collections;
using static GdUnit4.Assertions;
using Array = System.Array;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class GroundPlantPlacerTest
{
    [TestCase]
    public void EachPlantTakesItsShareOfTheRoll()
    {
        BlockType tallGrass = BlockRegistry.GetByKey("tall_grass");
        BlockType leaves = BlockRegistry.GetType(BlockId.Leaves);
        BiomeDefinition biome = new();
        biome.GroundPlants = new Dictionary<BlockType, double> { [tallGrass] = 0.3, [leaves] = 0.1 };
        AssertThat(GroundPlantPlacer.PickGroundPlantOrNull(biome, 0.0)).IsSame(tallGrass);
        AssertThat(GroundPlantPlacer.PickGroundPlantOrNull(biome, 0.29)).IsSame(tallGrass);
        AssertThat(GroundPlantPlacer.PickGroundPlantOrNull(biome, 0.31)).IsSame(leaves);
        AssertThat(GroundPlantPlacer.PickGroundPlantOrNull(biome, 0.41)).IsNull();
    }

    [TestCase]
    public void ABankIsDryOrFlushGroundBesideLowerWater()
    {
        ColumnGround ground = new(Vector2I.Zero, new TerrainShape(1, TestContent.World.Biomes));
        Array.Fill(ground.Heights, Terrain.WaterLevel);
        ground.Heights[ColumnGround.ToIndex(5, 5)] = Terrain.WaterLevel - 1;
        AssertThat(GroundPlantPlacer.IsNextToWater(ground, ColumnGround.ToIndex(6, 5))).IsTrue();
        AssertThat(GroundPlantPlacer.IsNextToWater(ground, ColumnGround.ToIndex(5, 4))).IsTrue();
        AssertThat(GroundPlantPlacer.IsNextToWater(ground, ColumnGround.ToIndex(5, 5))).IsFalse();
        AssertThat(GroundPlantPlacer.IsNextToWater(ground, ColumnGround.ToIndex(8, 5))).IsFalse();
    }

    [TestCase]
    public void HighGroundBesideWaterIsNoBank()
    {
        ColumnGround ground = new(Vector2I.Zero, new TerrainShape(1, TestContent.World.Biomes));
        Array.Fill(ground.Heights, Terrain.WaterLevel + 2);
        ground.Heights[ColumnGround.ToIndex(5, 5)] = Terrain.WaterLevel - 1;
        AssertThat(GroundPlantPlacer.IsNextToWater(ground, ColumnGround.ToIndex(6, 5))).IsFalse();
    }
}
