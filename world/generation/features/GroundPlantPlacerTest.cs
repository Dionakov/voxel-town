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
        ColumnPlan plan = new(Vector2I.Zero, new(1, TestContent.World.Biomes));
        Array.Fill(plan.Heights, Terrain.WaterLevel);
        plan.Heights[ColumnPlan.ToIndex(5, 5)] = Terrain.WaterLevel - 1;
        AssertThat(GroundPlantPlacer.IsNextToWater(plan, ColumnPlan.ToIndex(6, 5))).IsTrue();
        AssertThat(GroundPlantPlacer.IsNextToWater(plan, ColumnPlan.ToIndex(5, 4))).IsTrue();
        AssertThat(GroundPlantPlacer.IsNextToWater(plan, ColumnPlan.ToIndex(5, 5))).IsFalse();
        AssertThat(GroundPlantPlacer.IsNextToWater(plan, ColumnPlan.ToIndex(8, 5))).IsFalse();
    }

    [TestCase]
    public void HighGroundBesideWaterIsNoBank()
    {
        ColumnPlan plan = new(Vector2I.Zero, new(1, TestContent.World.Biomes));
        Array.Fill(plan.Heights, Terrain.WaterLevel + 2);
        plan.Heights[ColumnPlan.ToIndex(5, 5)] = Terrain.WaterLevel - 1;
        AssertThat(GroundPlantPlacer.IsNextToWater(plan, ColumnPlan.ToIndex(6, 5))).IsFalse();
    }
}
