using System;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public partial class GroundPlantPlacerTest
{
    [TestCase]
    public void EachPlantTakesItsShareOfTheRoll()
    {
        BlockType tallGrass = BlockRegistry.GetByKey("tall_grass");
        BlockType leaves = BlockRegistry.GetType(BlockRegistry.LeavesId);
        BiomeDefinition biome = new();
        biome.GroundPlants = new() { [tallGrass] = 0.3, [leaves] = 0.1 };
        AssertThat(GroundPlantPlacer.PickGroundPlantOrNull(biome, 0.0)).IsSame(tallGrass);
        AssertThat(GroundPlantPlacer.PickGroundPlantOrNull(biome, 0.29)).IsSame(tallGrass);
        AssertThat(GroundPlantPlacer.PickGroundPlantOrNull(biome, 0.31)).IsSame(leaves);
        AssertThat(GroundPlantPlacer.PickGroundPlantOrNull(biome, 0.41)).IsNull();
    }

    [TestCase]
    public void ABankIsDryOrFlushGroundBesideLowerWater()
    {
        ColumnGround ground = new(Vector2I.Zero, new(1, TestContent.World.Biomes));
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
        ColumnGround ground = new(Vector2I.Zero, new(1, TestContent.World.Biomes));
        Array.Fill(ground.Heights, Terrain.WaterLevel + 2);
        ground.Heights[ColumnGround.ToIndex(5, 5)] = Terrain.WaterLevel - 1;
        AssertThat(GroundPlantPlacer.IsNextToWater(ground, ColumnGround.ToIndex(6, 5))).IsFalse();
    }
}
