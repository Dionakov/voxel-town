using System.Linq;
using System;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public partial class TerrainShapeTest
{
    [TestCase]
    public void TheWorldCenterIsAGoodStart()
    {
        for (int noiseSeed = 0; noiseSeed < 60; noiseSeed++)
        {
            TerrainShape shape = new(noiseSeed, TestContent.World.Biomes);
            AssertThat(shape.GetBiome(0, 0).IsGoodStart).AppendFailureMessage($"seed {noiseSeed}").IsTrue();
        }
    }

    [TestCase]
    public void HeightsStayWithinBounds()
    {
        foreach (int noiseSeed in new int[] { 1, 42, 3293283 })
        {
            TerrainShape shape = new(noiseSeed, TestContent.World.Biomes);
            RandomNumberGenerator rng = new();
            rng.Seed = (ulong)noiseSeed;
            for (int sampleIndex = 0; sampleIndex < 5000; sampleIndex++)
            {
                Vector2I column = new Vector2I(rng.RandiRange(-20000, 20000), rng.RandiRange(-20000, 20000));
                AssertThat(shape.Sample(column.X, column.Y).SurfaceHeight).AppendFailureMessage($"seed {noiseSeed}, column {column}")
                    .IsBetween(Terrain.MinSurfaceHeight, Terrain.MaxSurfaceHeight);
            }
        }
    }

    [TestCase]
    public void EveryGridCellHasABiome()
    {
        BiomeDefinition[] grid = TestContent.World.Biomes.BuildGrid(Terrain.LandformCount, Terrain.ClimateCount);
        AssertThat(grid.Length).IsEqual(Terrain.LandformCount * Terrain.ClimateCount);
        AssertThat(grid.Contains(null)).IsFalse();
    }

    [TestCase]
    public void LowGroundIsFloodedUpToTheWaterLevel()
    {
        TerrainGenerator generator = new(42, TestContent.World);
        int waterLayer = Mathf.FloorToInt(Terrain.WaterLevel / (double)ChunkData.ChunkSize);
        int floodedCount = 0;
        for (int chunkX = -60; chunkX < 60; chunkX += 4)
        {
            Vector3I chunkPosition = new Vector3I(chunkX, waterLayer, 0);
            ChunkData data = generator.Generate(chunkPosition);
            for (int x = 0; x < ChunkData.ChunkSize; x++)
            {
                Vector3I surface = new Vector3I(x, Mathf.PosMod(Terrain.WaterLevel - 1, ChunkData.ChunkSize), 0);
                Vector3I block = WorldCoords.ChunkToBlock(chunkPosition) + surface;
                if (generator.GetSurfaceHeight(block.X, block.Z) >= Terrain.WaterLevel)
                    continue;
                int blockId = data.GetBlock(surface);
                if (BlockRegistry.IsNodePart(blockId))
                    continue;
                floodedCount += 1;
                AssertThat(new int[] { BlockRegistry.WaterId, BlockRegistry.IceId }).Contains(blockId);
            }
        }
        AssertThat(floodedCount).IsGreater(0);
    }

    [TestCase]
    public void ThereIsWoodNearTheStart()
    {
        for (int noiseSeed = 0; noiseSeed < 20; noiseSeed++)
        {
            TerrainShape shape = new(noiseSeed, TestContent.World.Biomes);
            bool isWoodFound = Enumerable.Range(0, 8).Any(step =>
            {
                Vector2I column = (Vector2I)(Vector2.FromAngle((float)(step * Math.Tau / 8.0)) * Terrain.StartVarietyRadius);
                return shape.GetBiome(column.X, column.Y).TreeDensity >= Terrain.WoodedTreeDensity;
            });
            AssertThat(isWoodFound).AppendFailureMessage($"seed {noiseSeed}").IsTrue();
        }
    }
}
