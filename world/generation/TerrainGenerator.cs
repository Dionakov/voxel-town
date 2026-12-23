using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Builds a chunk's blocks: the biome columns, then the features drawn over them.</summary>
public class TerrainGenerator
{
    public const int MaxColumnPlans = 64;
    public static readonly BlockType Clay = GD.Load<BlockType>("res://blocks/data/clay.tres");

    public static ChunkData EmptyChunk { get; set; } = ChunkData.FilledWith(BlockRegistry.AirId);
    public static ChunkData StoneChunk { get; set; } = ChunkData.FilledWith(BlockRegistry.StoneId);

    private TerrainShape _shape;
    private NodePlacer _nodes;
    private LandmarkPlacer _landmarks;
    private GroundPatchPlacer _groundPatches;
    private OldRoadPlacer _oldRoads;
    private TreePlacer _trees;
    private GroundPlantPlacer _groundPlants;
    private ForagePlacer _forage;
    private readonly FastNoiseLite _clayNoise = new();
    private readonly PlanCache<ColumnPlan> _plans;

    public TerrainGenerator(int noiseSeed, WorldContent content)
    {
        _plans = new PlanCache<ColumnPlan>(MaxColumnPlans, PlanColumn);
        _shape = new TerrainShape(noiseSeed, content.Biomes);
        _clayNoise.Seed = noiseSeed - 3;
        _clayNoise.Frequency = 0.05f;
        _nodes = new NodePlacer(noiseSeed, _shape);
        _landmarks = new LandmarkPlacer(noiseSeed, _shape, _nodes, content.Landmarks);
        _groundPatches = new GroundPatchPlacer(noiseSeed);
        _oldRoads = new OldRoadPlacer(noiseSeed, _landmarks);
        _trees = new TreePlacer(noiseSeed, _shape);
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

    public BiomeDefinition GetBiome(int blockX, int blockZ) => _shape.GetBiome(blockX, blockZ);

    /// <summary>The landmark that covers this column, if any.</summary>
    public LandmarkPlan FindLandmarkOrNull(int blockX, int blockZ) => _landmarks.FindAt(new Vector2I(blockX, blockZ));

    public Vector3I FindNearestNodeAnchor(int blockX, int blockZ) =>
        _nodes.FindNearest(new Vector2I(blockX, blockZ)).Anchor;

    /// <summary>May return the shared EmptyChunk or StoneChunk: duplicate it before editing it.</summary>
    public ChunkData Generate(Vector3I chunkPosition)
    {
        Vector3I chunkStart = chunkPosition * ChunkData.ChunkSize;
        ColumnPlan plan = _plans.GetPlan(new Vector2I(chunkStart.X, chunkStart.Z));
        int highestBlock = Mathf.Max(Mathf.Max(plan.MaxHeight, Terrain.WaterLevel) + TreePlacer.MaxHeight, plan.HighestLandmarkBlock);
        if (chunkStart.Y > highestBlock + ChunkData.PadSize)
            return EmptyChunk;
        if (chunkStart.Y + ChunkData.ChunkSize < GetLowestNonStone(plan))
            return StoneChunk;

        ChunkCanvas canvas = FillColumns(plan, chunkStart.Y);
        // Nodes first: they overwrite the terrain, and trees only write over air. Plants last, on
        // the spots trees and nodes left.
        List<Vector3I> nodeAnchors = _nodes.DrawAndGetAnchorsInChunk(canvas, chunkStart, plan.Nodes);
        nodeAnchors.AddRange(_nodes.DrawAndGetAnchorsInChunk(canvas, chunkStart, plan.LandmarkNodes));
        _groundPatches.Draw(canvas, chunkStart.Y, plan);
        _oldRoads.Draw(canvas, chunkStart.Y, plan);
        _landmarks.Draw(canvas, chunkStart, plan);
        _trees.Draw(canvas, chunkStart, plan.Trees);
        _groundPlants.Draw(canvas, chunkStart.Y, plan);
        return canvas.ToChunkData(nodeAnchors);
    }

    private ColumnPlan PlanColumn(Vector2I columnStart)
    {
        ColumnPlan plan = new(columnStart, _shape);
        plan.Nodes = _nodes.PlanNodesNearChunk(columnStart, TreePlacer.Reach + TreePlacer.NodeClearance);
        _landmarks.AddLandmarksTo(plan);
        plan.GroundPatches = _groundPatches.PlanPatches(plan);
        _oldRoads.AddRoadsTo(plan);
        plan.Trees = _trees.PlanTreesNearChunk(columnStart, plan.Nodes, plan.Landmarks);
        plan.Trees = plan.Trees.Where(tree => !OldRoadPlacer.IsOnRoad(new Vector2I(tree.Base.X, tree.Base.Z), plan.Roads)).ToList();
        plan.GroundPlants = _groundPlants.PlanPlants(plan);
        _forage.AddPatchesTo(plan);
        return plan;
    }

    /// <summary>The layers just under the surface and a node's bottom layer are something else than stone.</summary>
    private static int GetLowestNonStone(ColumnPlan plan)
    {
        int lowest = plan.LowestNonStone;
        foreach (NodePlacer.NodePlan node in plan.Nodes)
        {
            lowest = Mathf.Min(lowest, node.Anchor.Y);
        }
        return lowest;
    }

    private ChunkCanvas FillColumns(ColumnPlan plan, int chunkStartY)
    {
        byte[] blocks = new byte[plan.Heights.Length * ChunkData.DataSize];
        int airCount = 0;
        for (int index = 0; index < plan.Heights.Length; index++)
        {
            int surfaceHeight = plan.Heights[index];
            BiomeDefinition biome = plan.Biomes[index];
            Vector2I block = plan.ToBlock(index);
            biome.GetColumn(surfaceHeight, chunkStartY, block.X, block.Y).CopyTo(blocks, index * ChunkData.DataSize);
            if (surfaceHeight <= Terrain.WaterLevel)
            {
                AddWater(blocks, index * ChunkData.DataSize, surfaceHeight, chunkStartY, GetWaterBedId(biome, block), biome.IsFrozen);
            }
            if (!ColumnPlan.IsPadding(index))
            {
                airCount += CountAirAbove(Mathf.Max(surfaceHeight, Terrain.WaterLevel), chunkStartY);
            }
        }
        return new ChunkCanvas(blocks, airCount);
    }

    private int GetWaterBedId(BiomeDefinition biome, Vector2I block)
    {
        bool isClay = !biome.IsFrozen && _clayNoise.GetNoise2D(block.X, block.Y) > Terrain.ClayNoiseThreshold;
        return isClay ? Clay.GetId() : biome.ShoreBlock.Id;
    }

    /// <summary>How many of the chunk's own blocks, padding excluded, are at topHeight or higher.</summary>
    private static int CountAirAbove(int topHeight, int chunkStartY) =>
        ChunkData.ChunkSize - Mathf.Clamp(topHeight - chunkStartY, 0, ChunkData.ChunkSize);

    /// <summary>
    /// Puts the bed and the water in one column of blocks. columnFirstIndex: where the column,
    /// padding included, starts in blocks.
    /// </summary>
    internal static void AddWater(byte[] blocks, int columnFirstIndex, int surfaceHeight, int chunkStartY, int bedId, bool isFrozen)
    {
        int bedY = surfaceHeight - 1;
        int topWaterY = Terrain.WaterLevel - 1;
        int lowestStoredY = chunkStartY - ChunkData.PadSize;
        int highestStoredY = lowestStoredY + ChunkData.DataSize - 1;
        for (int y = Mathf.Max(bedY, lowestStoredY); y < Mathf.Min(topWaterY, highestStoredY) + 1; y++)
        {
            int blockIndex = columnFirstIndex + y - lowestStoredY;
            if (y == bedY)
            {
                blocks[blockIndex] = (byte)bedId;
            }
            else if (isFrozen && y == topWaterY)
            {
                blocks[blockIndex] = (byte)BlockRegistry.IceId;
            }
            else
            {
                blocks[blockIndex] = (byte)BlockRegistry.WaterId;
            }
        }
    }
}
