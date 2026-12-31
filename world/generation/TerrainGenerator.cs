using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Builds a chunk's blocks: the biome columns, then the features drawn over them.</summary>
public class TerrainGenerator
{
    private const int MaxColumnPlans = 64;
    private const int RuinCellsAround = 8;
    private static readonly BlockType Clay = GD.Load<BlockType>("res://blocks/data/clay.tres");

    public static readonly ChunkData EmptyChunk = ChunkData.FilledWith(BlockId.Air);
    public static readonly ChunkData StoneChunk = ChunkData.FilledWith(BlockId.Stone);

    private readonly TerrainShape _shape;
    private readonly NodePlacer _nodes;
    private readonly LandmarkPlacer _landmarks;
    private readonly GroundPatchPlacer _groundPatches;
    private readonly OldRoadPlacer _oldRoads;
    private readonly TreePlacer _trees;
    private readonly GroundPlantPlacer _groundPlants;
    private readonly ForagePlacer _forage;
    private readonly FastNoiseLite _clayNoise = new();
    private readonly PlanCache<ColumnPlan> _plans;

    public int Seed { get; }

    public TerrainGenerator(int noiseSeed, WorldContent content)
    {
        Seed = noiseSeed;
        _plans = new PlanCache<ColumnPlan>(MaxColumnPlans, PlanColumn);
        _shape = new TerrainShape(noiseSeed, content.Biomes);
        _clayNoise.Seed = noiseSeed - 3;
        _clayNoise.Frequency = 0.05f;
        _nodes = new NodePlacer(noiseSeed, _shape);
        _landmarks = new LandmarkPlacer(noiseSeed, _shape, _nodes, content.Landmarks);
        _groundPatches = new GroundPatchPlacer(noiseSeed);
        _oldRoads = new OldRoadPlacer(noiseSeed, _landmarks);
        _trees = new TreePlacer(noiseSeed, _shape, StarterTrees.Plan(noiseSeed, _shape, _nodes));
        _groundPlants = new GroundPlantPlacer(noiseSeed);
        _forage = new ForagePlacer(noiseSeed, _shape, content.ForageKinds);
        // Rebuilt here rather than once so the terrain lab picks up edited biomes. They don't
        // depend on the seed, so rebuilding them on the shared biomes is harmless.
        foreach (BiomeDefinition biome in content.Biomes.All)
        {
            biome.BuildColumnTemplates();
        }
    }

    public int GetSurfaceHeight(int blockX, int blockZ) => _shape.GetSurfaceHeight(blockX, blockZ);

    /// <summary>The first block above the ground.</summary>
    public Vector3I GetSpawnPosition(Vector2I column) => new(column.X, 1 + GetSurfaceHeight(column.X, column.Y), column.Y);

    public BiomeDefinition GetBiome(int blockX, int blockZ) => _shape.GetBiome(blockX, blockZ);

    /// <summary>The landmark that covers this column, if any.</summary>
    public LandmarkPlan? FindLandmarkOrNull(int blockX, int blockZ) => _landmarks.FindAt(new Vector2I(blockX, blockZ));

    /// <summary>The landmarks that people built, up to about 1,200 blocks away. The nearest one is first.</summary>
    /// <param name="comesFirst">Optional. Ruins for which it is true come before all the others.</param>
    public IEnumerable<LandmarkPlan> ListRuins(Vector3I around, Func<LandmarkPlan, bool>? comesFirst = null) =>
        _landmarks.ListRuins(new Vector2I(around.X, around.Z), RuinCellsAround, comesFirst);

    /// <summary>The same, up to about 150 blocks away. It is fast enough to call every few seconds.</summary>
    public IEnumerable<LandmarkPlan> ListRuinsNear(Vector3I around) => _landmarks.ListRuins(new Vector2I(around.X, around.Z), cellsAround: 1);

    public Vector3I FindNearestNodeAnchor(int blockX, int blockZ) =>
        _nodes.FindNearest(new Vector2I(blockX, blockZ)).Anchor;

    /// <summary>May return the shared EmptyChunk or StoneChunk: duplicate it before editing it.</summary>
    public ChunkData Generate(Vector3I chunkPosition)
    {
        Vector3I chunkStart = chunkPosition * ChunkData.ChunkSize;
        ColumnPlan plan = _plans.GetPlan(new Vector2I(chunkStart.X, chunkStart.Z));
        if (chunkStart.Y > plan.HighestBlock + ChunkData.PadSize)
            return EmptyChunk;
        if (chunkStart.Y + ChunkData.ChunkSize < plan.LowestNonStone)
            return StoneChunk;

        ColumnGround ground = plan.Ground;
        ChunkCanvas canvas = FillColumns(ground, chunkStart.Y);
        // Nodes first: they overwrite the terrain, and trees only write over air. Plants last, on
        // the spots trees and nodes left.
        IReadOnlyList<Vector3I> nodeAnchors = _nodes.DrawAndGetAnchorsInChunk(canvas, chunkStart, plan.Nodes.Concat(plan.Landmarks.Nodes));
        _groundPatches.Draw(canvas, chunkStart.Y, ground, plan.GroundPatches);
        _oldRoads.Draw(canvas, chunkStart.Y, ground, plan.RoadColumns);
        _landmarks.Draw(canvas, chunkStart, plan.Landmarks);
        _trees.Draw(canvas, chunkStart, plan.Trees);
        _groundPlants.Draw(canvas, chunkStart.Y, ground, plan.GroundPlants);
        return canvas.ToChunkData(nodeAnchors);
    }

    private ColumnPlan PlanColumn(Vector2I columnStart)
    {
        ColumnGround ground = new(columnStart, _shape);
        IReadOnlyList<NodePlan> nodes = _nodes.PlanNodesNearChunk(columnStart, TreePlacer.Reach + TreePlacer.NodeClearance);
        IReadOnlyList<OldRoad> roads = _oldRoads.FindRoadsNear(columnStart);
        return new ColumnPlan(
            ground,
            nodes,
            _landmarks.PlanPieces(ground),
            _groundPatches.PlanPatches(ground),
            _oldRoads.PlanGravel(ground, roads),
            _trees.PlanTreesNearChunk(columnStart, nodes, _landmarks.FindSitesNear(ground), roads),
            PlanGroundPlants(ground));
    }

    /// <summary>The plants on the ground, by column index. A forage patch replaces the biome's own plants.</summary>
    private Dictionary<int, BlockId> PlanGroundPlants(ColumnGround ground)
    {
        Dictionary<int, BlockId> plants = new(_groundPlants.PlanPlants(ground));
        foreach ((int index, BlockId blockId) in _forage.PlanPlants(ground))
        {
            plants[index] = blockId;
        }
        return plants;
    }

    private ChunkCanvas FillColumns(ColumnGround ground, int chunkStartY)
    {
        BlockId[] blocks = new BlockId[ColumnGround.ColumnCount * ChunkData.DataSize];
        int airCount = 0;
        for (int index = 0; index < ColumnGround.ColumnCount; index++)
        {
            int surfaceHeight = ground.Heights[index];
            BiomeDefinition biome = ground.Biomes[index];
            Vector2I block = ground.ToBlock(index);
            biome.GetColumn(surfaceHeight, chunkStartY, block.X, block.Y).CopyTo(blocks, index * ChunkData.DataSize);
            if (surfaceHeight <= Terrain.WaterLevel)
            {
                AddWater(blocks, index * ChunkData.DataSize, surfaceHeight, chunkStartY, GetWaterBedId(biome, block), biome.IsFrozen);
            }
            if (!ColumnGround.IsPadding(index))
            {
                airCount += CountAirAbove(Mathf.Max(surfaceHeight, Terrain.WaterLevel), chunkStartY);
            }
        }
        return new ChunkCanvas(blocks, airCount);
    }

    private BlockId GetWaterBedId(BiomeDefinition biome, Vector2I block)
    {
        bool isClay = !biome.IsFrozen && _clayNoise.GetNoise2D(block.X, block.Y) > Terrain.ClayNoiseThreshold;
        return isClay ? Clay.Id : biome.ShoreBlock.Id;
    }

    /// <summary>How many of the chunk's own blocks, padding excluded, are at topHeight or higher.</summary>
    private static int CountAirAbove(int topHeight, int chunkStartY) =>
        ChunkData.ChunkSize - Mathf.Clamp(topHeight - chunkStartY, 0, ChunkData.ChunkSize);

    /// <summary>
    /// Puts the bed and the water in one column of blocks. columnFirstIndex: where the column,
    /// padding included, starts in blocks.
    /// </summary>
    internal static void AddWater(BlockId[] blocks, int columnFirstIndex, int surfaceHeight, int chunkStartY, BlockId bedId, bool isFrozen)
    {
        int bedY = surfaceHeight - 1;
        const int topWaterY = Terrain.WaterLevel - 1;
        int lowestStoredY = chunkStartY - ChunkData.PadSize;
        int highestStoredY = lowestStoredY + ChunkData.DataSize - 1;
        for (int y = Mathf.Max(bedY, lowestStoredY); y < Mathf.Min(topWaterY, highestStoredY) + 1; y++)
        {
            int blockIndex = columnFirstIndex + y - lowestStoredY;
            if (y == bedY)
            {
                blocks[blockIndex] = bedId;
            }
            else if (isFrozen && y == topWaterY)
            {
                blocks[blockIndex] = BlockId.Ice;
            }
            else
            {
                blocks[blockIndex] = BlockId.Water;
            }
        }
    }
}
