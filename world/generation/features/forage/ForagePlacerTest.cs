using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public partial class ForagePlacerTest
{
    [TestCase]
    public void TwoChunksAgreeOnTheColumnsTheyShare()
    {
        TerrainShape shape = new(1, TestContent.World.Biomes);
        ForagePlacer placer = new(1, shape, [GrowsInEveryCell()]);
        ColumnPlan west = new(Vector2I.Zero, shape);
        ColumnPlan east = new(new Vector2I(ChunkData.ChunkSize, 0), shape);
        placer.AddPatchesTo(west);
        placer.AddPatchesTo(east);
        AssertThat(west.GroundPlants).IsNotEmpty();
        foreach (int z in ChunkData.CoordsWithPadding)
        {
            foreach (int xInEast in new int[] { -1, 0 })
            {
                bool inWest = west.GroundPlants.ContainsKey(ColumnPlan.ToIndex(ChunkData.ChunkSize + xInEast, z));
                bool inEast = east.GroundPlants.ContainsKey(ColumnPlan.ToIndex(xInEast, z));
                AssertThat(inWest).AppendFailureMessage($"x {xInEast}, z {z}").IsEqual(inEast);
            }
        }
    }

    private static ForageKind GrowsInEveryCell()
    {
        ForageKind kind = new();
        kind.Block = BlockRegistry.GetByKey("tall_grass");
        kind.Biomes = TestContent.World.Biomes.All.Select(biome => biome.Name).ToArray();
        kind.PatchChance = 1.0;
        kind.PatchRadius = ForagePlacer.MaxPatchRadius;
        kind.Density = 1.0;
        return kind;
    }
}
