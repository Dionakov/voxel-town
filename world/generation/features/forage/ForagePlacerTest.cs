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
    private List<ForageKind> _kindsBefore = [];

    /// <summary>One kind, in every cell of every biome.</summary>
    [BeforeTest]
    public void BeforeTest()
    {
        _kindsBefore = ForagePlacer.Kinds;
        ForageKind kind = new();
        kind.Block = BlockRegistry.GetByKey("tall_grass");
        kind.Biomes = BiomeRegistry.Biomes.Select(biome => biome.Name).ToArray();
        kind.PatchChance = 1.0;
        kind.PatchRadius = ForagePlacer.MaxPatchRadius;
        kind.Density = 1.0;
        ForagePlacer.Kinds = [kind];
    }

    [AfterTest]
    public void AfterTest()
    {
        ForagePlacer.Kinds = _kindsBefore;
    }

    [TestCase]
    public void TwoChunksAgreeOnTheColumnsTheyShare()
    {
        TerrainShape shape = new(1);
        ForagePlacer placer = new(1, shape);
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
}
