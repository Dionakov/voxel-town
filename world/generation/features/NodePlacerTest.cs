using System.Collections.Generic;
using System.Linq;
using System;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public partial class NodePlacerTest
{
    public static readonly int[] Seeds = [0, 1, 42, 3293283, 987654321, -1];
    public const int SampleCellsPerSide = 60;

    [TestCase]
    public void StartersAreIronCopperAndCoalNearTheCenter()
    {
        for (int noiseSeed = 0; noiseSeed < 100; noiseSeed++)
        {
            List<NodePlacer.NodePlan> starters = Placer(noiseSeed).GetStarters();
            List<StringName> kinds = [];
            foreach (NodePlacer.NodePlan starter in starters)
            {
                ResourceNodeType nodeType = NodeType(starter);
                kinds.Add(nodeType.Kind);
                AssertThat(nodeType.Purity).AppendFailureMessage($"seed {noiseSeed}").IsNotEqual(NodePurity.Pure);
                foreach (Vector3I cell in NodeFootprint.GetCells(starter.Anchor))
                {
                    AssertThat((double)new Vector2(cell.X, cell.Z).Length()).AppendFailureMessage($"seed {noiseSeed}").IsBetween(30.0, 80.0);
                }
            }
            AssertThat(kinds).ContainsExactlyInAnyOrder("iron", "copper", "coal");
        }
    }

    [TestCase]
    public void StartersAreNotUnderWater()
    {
        for (int noiseSeed = 0; noiseSeed < 100; noiseSeed++)
        {
            TerrainShape shape = new(noiseSeed, TestContent.World.Biomes);
            foreach (NodePlacer.NodePlan starter in Placer(noiseSeed).GetStarters())
            {
                AssertThat(shape.GetSurfaceHeight(starter.Anchor.X, starter.Anchor.Z))
                    .AppendFailureMessage($"seed {noiseSeed}").IsGreaterEqual(Terrain.WaterLevel);
            }
        }
    }

    [TestCase]
    public void StartersAreSpreadAroundTheCenter()
    {
        double roundingDegrees = 3.0;
        for (int noiseSeed = 0; noiseSeed < 100; noiseSeed++)
        {
            List<NodePlacer.NodePlan> starters = Placer(noiseSeed).GetStarters();
            for (int index = 0; index < starters.Count; index++)
            {
                double angle = ((Vector2)starters[index].GetColumn()).Angle();
                double nextAngle = ((Vector2)starters[(index + 1) % starters.Count].GetColumn()).Angle();
                AssertThat(Mathf.RadToDeg(Mathf.Abs(Mathf.AngleDifference(angle, nextAngle))))
                    .AppendFailureMessage($"seed {noiseSeed}").IsBetween(120.0 - 40.0 - roundingDegrees, 120.0 + 40.0 + roundingDegrees);
            }
        }
    }

    [TestCase]
    public void NodesAreAtLeast8BlocksApart()
    {
        foreach (int noiseSeed in Seeds)
        {
            NodePlacer placer = Placer(noiseSeed);
            List<NodePlacer.NodePlan> nodes = PlanSquareOfCellsAroundCenter(placer, 12);
            nodes.AddRange(placer.GetStarters());
            for (int index = 0; index < nodes.Count; index++)
            {
                for (int other = index + 1; other < nodes.Count; other++)
                {
                    AssertThat((double)nodes[index].GetColumn().DistanceTo(nodes[other].GetColumn()))
                        .AppendFailureMessage($"seed {noiseSeed}").IsGreaterEqual(8.0);
                }
            }
        }
    }

    [TestCase]
    public void AThirdOfTheCellsHaveANodeOfEquallyCommonKinds()
    {
        List<NodePlacer.NodePlan> nodes = PlanSquareOfCellsAroundCenter(Placer(42), SampleCellsPerSide);
        AssertThat(nodes.Count / (double)(SampleCellsPerSide * SampleCellsPerSide)).IsBetween(0.32, 0.38);
        Dictionary<StringName, int> countByKind = [];
        foreach (NodePlacer.NodePlan node in nodes)
        {
            StringName kind = NodeType(node).Kind;
            countByKind[kind] = countByKind.GetValueOrDefault(kind, 0) + 1;
        }
        AssertThat(countByKind.Keys).ContainsExactlyInAnyOrder("coal", "iron", "copper", "limestone");
        foreach (StringName kind in countByKind.Keys)
        {
            AssertThat(countByKind[kind] / (double)nodes.Count).AppendFailureMessage(kind).IsBetween(0.2, 0.3);
        }
    }

    [TestCase]
    public void EveryBiomeHasTheSameWeights()
    {
        foreach (BiomeDefinition biome in TestContent.World.Biomes.All)
        {
            AssertThat(biome.WeightByNodeKind).AppendFailureMessage(biome.Name)
                .IsEqual(new Godot.Collections.Dictionary<StringName, int> { ["coal"] = 25, ["iron"] = 25, ["copper"] = 25, ["limestone"] = 25 });
        }
    }

    [TestCase(0.0, new float[] { 50.0f, 40.0f, 10.0f })]
    [TestCase(500.0, new float[] { 35.0f, 42.5f, 22.5f })]
    [TestCase(1000.0, new float[] { 20.0f, 45.0f, 35.0f })]
    [TestCase(5000.0, new float[] { 20.0f, 45.0f, 35.0f })]
    public void PurityImprovesWithDistance(double distance, float[] expected)
    {
        AssertThat(NodePlacer.GetWeightByPurity(distance)).IsEqual(expected);
    }

    [TestCase(0.0, 0)]
    [TestCase(0.49, 0)]
    [TestCase(0.5, 2)]
    [TestCase(0.99, 2)]
    [TestCase(1.0, 2)] // randf() includes 1
    public void PickWeightedIndexSkipsZeroWeights(double roll, int expected)
    {
        AssertThat(NodePlacer.PickWeightedIndex([50.0f, 0.0f, 50.0f], roll)).IsEqual(expected);
    }

    [TestCase(new int[] { 0, 0, 0, 0 }, 0)]
    [TestCase(new int[] { 1, 0, 0, 0 }, 0)]
    [TestCase(new int[] { 2, 5, 1, 0 }, 2)] // first flat enough, not flattest
    [TestCase(new int[] { 4, 3, 2, 6 }, 2)]
    [TestCase(new int[] { 3, 2, 2, 3 }, 1)]
    public void PickSpotAvoidsSteepGround(int[] risePerSpot, int expected)
    {
        int blocksBetweenSpots = 10;
        List<Vector2I> spots = [];
        for (int index = 0; index < risePerSpot.Length; index++)
        {
            spots.Add(new Vector2I(index * blocksBetweenSpots, 0));
        }
        Func<int, int, int> getHeight = (x, _) =>
        {
            int spotIndex = Mathf.FloorToInt(x / (double)blocksBetweenSpots);
            bool isSecondColumn = x % blocksBetweenSpots == 1;
            return 70 + (isSecondColumn ? risePerSpot[spotIndex] : 0);
        };
        AssertThat(NodePlacer.PickFirstFlatOrFlattestSpot(spots, getHeight)).IsEqual(spots[expected]);
    }

    [TestCase]
    public void TheGroundRarelyBuriesABoulder()
    {
        TerrainShape shape = new(42, TestContent.World.Biomes);
        List<NodePlacer.NodePlan> nodes = PlanSquareOfCellsAroundCenter(new(42, shape), SampleCellsPerSide);
        int buriedCount = 0;
        foreach (NodePlacer.NodePlan node in nodes)
        {
            int highest = 0;
            foreach (Vector3I cell in NodeFootprint.GetCells(node.Anchor))
            {
                highest = Mathf.Max(highest, shape.GetSurfaceHeight(cell.X, cell.Z));
            }
            int lowest = node.Anchor.Y + 1;
            if (highest - lowest > NodePlacer.MaxFootprintGroundRise)
            {
                buriedCount += 1;
            }
        }
        AssertThat(buriedCount / (double)nodes.Count).IsLess(0.03);
    }

    [TestCase]
    public void NeighborChunksAgreeOnTheBlocksBothStore()
    {
        foreach (int noiseSeed in new int[] { 42, 3293283 })
        {
            TerrainGenerator generator = new(noiseSeed, TestContent.World);
            foreach (NodePlacer.NodePlan starter in Placer(noiseSeed).GetStarters())
            {
                Vector3I center = WorldCoords.BlockToChunk(starter.Anchor);
                Dictionary<Vector3I, ChunkData> chunks = [];
                foreach (Vector3I offset in OffsetsAround())
                {
                    chunks[center + offset] = generator.Generate(center + offset);
                }
                foreach (Vector3I offset in OffsetsAround())
                {
                    AssertThat(CountMismatches(chunks[center], chunks[center + offset], offset))
                        .AppendFailureMessage($"seed {noiseSeed}, chunk {center}, neighbor {offset}").IsZero();
                }
            }
        }
    }

    [TestCase]
    public void ANodeIsWholeInTheWorldAndListedOnce()
    {
        foreach (int noiseSeed in Seeds)
        {
            TerrainGenerator generator = new(noiseSeed, TestContent.World);
            NodePlacer placer = Placer(noiseSeed);
            List<NodePlacer.NodePlan> nodes = PlanSquareOfCellsAroundCenter(placer, 4);
            nodes.AddRange(placer.GetStarters());
            foreach (NodePlacer.NodePlan node in nodes)
            {
                int listedCount = 0;
                Dictionary<Vector3I, ChunkData> chunks = [];
                foreach (Vector3I cell in NodeFootprint.GetCells(node.Anchor))
                {
                    Vector3I chunkPosition = WorldCoords.BlockToChunk(cell);
                    if (!chunks.ContainsKey(chunkPosition))
                    {
                        chunks[chunkPosition] = generator.Generate(chunkPosition);
                        listedCount += chunks[chunkPosition].NodeAnchors.Count(value => value == node.Anchor - WorldCoords.ChunkToBlock(chunkPosition));
                    }
                    int expectedId = cell == node.Anchor ? node.BlockId : BlockRegistry.NodeFillerId;
                    AssertThat(chunks[chunkPosition].GetBlock(WorldCoords.BlockToLocal(cell))).IsEqual(expectedId);
                }
                AssertThat(listedCount).AppendFailureMessage($"seed {noiseSeed}, node {node.Anchor}").IsEqual(1);
            }
        }
    }

    [TestCase]
    public void TreesKeepClearOfNodesAndDontMove()
    {
        int removedCount = 0;
        foreach (int noiseSeed in Seeds)
        {
            TerrainShape shape = new(noiseSeed, TestContent.World.Biomes);
            NodePlacer placer = new(noiseSeed, shape);
            TreePlacer trees = new(noiseSeed, shape);
            List<NodePlacer.NodePlan> noNodes = [];
            foreach (NodePlacer.NodePlan node in PlanSquareOfCellsAroundCenter(placer, 6))
            {
                Vector3I chunkStart = WorldCoords.ChunkToBlock(WorldCoords.BlockToChunk(node.Anchor));
                List<NodePlacer.NodePlan> nodes = placer.PlanNodesNearChunk(new Vector2I(chunkStart.X, chunkStart.Z), TreePlacer.Reach + TreePlacer.NodeClearance);
                List<Vector2I> trunks = FindTrunkColumns(trees, chunkStart, nodes);
                foreach (Vector2I trunk in FindTrunkColumns(trees, chunkStart, noNodes))
                {
                    bool isClear = nodes.All(near => !near.IsFootprintWithin(3, trunk));
                    AssertThat(trunks.Contains(trunk)).AppendFailureMessage($"seed {noiseSeed}, trunk {trunk}").IsEqual(isClear);
                    if (!isClear)
                    {
                        removedCount += 1;
                    }
                }
            }
        }
        AssertThat(removedCount).AppendFailureMessage("no tree near a node: this test proves nothing").IsGreater(0);
    }

    [TestCase]
    public void IsFootprintWithin()
    {
        NodePlacer.NodePlan node = new(new Vector3I(10, 64, 20), 0);
        AssertThat(node.IsFootprintWithin(3, new Vector2I(7, 17))).IsTrue();
        AssertThat(node.IsFootprintWithin(3, new Vector2I(6, 20))).IsFalse();
        AssertThat(node.IsFootprintWithin(3, new Vector2I(14, 24))).IsTrue();
        AssertThat(node.IsFootprintWithin(3, new Vector2I(15, 20))).IsFalse();
    }

    [TestCase]
    public void FindNearestMatchesAFullSearch()
    {
        NodePlacer placer = Placer(42);
        List<NodePlacer.NodePlan> nodes = PlanSquareOfCellsAroundCenter(placer, 40);
        nodes.AddRange(placer.GetStarters());
        foreach (Vector2I column in new Vector2I[] { new Vector2I(6, 6), new Vector2I(-300, 120), new Vector2I(410, -388) })
        {
            double smallestDistance = double.PositiveInfinity;
            foreach (NodePlacer.NodePlan node in nodes)
            {
                smallestDistance = Mathf.Min(smallestDistance, (double)node.GetColumn().DistanceTo(column));
            }
            AssertThat((double)placer.FindNearest(column).GetColumn().DistanceTo(column)).IsEqual(smallestDistance);
        }
    }

    [TestCase]
    public void SavedEditsOnANodeAreDroppedAndOthersStay()
    {
        NodePlacer.NodePlan node = Placer(42).GetStarters()[0];
        Vector3I chunkPosition = WorldCoords.BlockToChunk(node.Anchor);
        ChunkData data = new TerrainGenerator(42, TestContent.World).Generate(chunkPosition).Duplicate();
        Vector3I onNode = WorldCoords.BlockToLocal(node.Anchor);
        Vector3I beside = new Vector3I(Mathf.PosMod(onNode.X + 8, 16), onNode.Y, onNode.Z);
        Dictionary<int, int> edits = new()
        {
            [ChunkMap.LocalToEditIndex(onNode)] = BlockRegistry.AirId,
            [ChunkMap.LocalToEditIndex(beside)] = BlockRegistry.LogId,
        };
        ChunkMap.ApplyEdits(data, new Dictionary<Vector3I, Dictionary<int, int>> { [Vector3I.Zero] = edits });
        AssertThat(data.GetBlock(onNode)).IsEqual(node.BlockId);
        AssertThat(data.GetBlock(beside)).IsEqual(BlockRegistry.LogId);
    }

    private NodePlacer Placer(int noiseSeed) => new NodePlacer(noiseSeed, new TerrainShape(noiseSeed, TestContent.World.Biomes));

    private ResourceNodeType NodeType(NodePlacer.NodePlan node) => BlockRegistry.GetType(node.BlockId).ResourceNode;

    private List<NodePlacer.NodePlan> PlanSquareOfCellsAroundCenter(NodePlacer placer, int cellsPerSide)
    {
        List<NodePlacer.NodePlan> nodes = [];
        int first = -Mathf.FloorToInt(cellsPerSide / 2.0);
        for (int cellZ = first; cellZ < first + cellsPerSide; cellZ++)
        {
            for (int cellX = first; cellX < first + cellsPerSide; cellX++)
            {
                NodePlacer.NodePlan node = placer.PlanNodeOrNull(new Vector2I(cellX, cellZ));
                if (node != null)
                {
                    nodes.Add(node);
                }
            }
        }
        return nodes;
    }

    private List<Vector3I> OffsetsAround()
    {
        List<Vector3I> offsets = [];
        for (int x = -1; x < 2; x++)
        {
            for (int y = -1; y < 2; y++)
            {
                for (int z = -1; z < 2; z++)
                {
                    offsets.Add(new Vector3I(x, y, z));
                }
            }
        }
        return offsets;
    }

    /// <summary>
    /// Plants in the padding don't count: a chunk can't tell if the ground under them was dug, and
    /// its meshes don't need them.
    /// </summary>
    private int CountMismatches(ChunkData a, ChunkData b, Vector3I chunksFromAToB)
    {
        int count = 0;
        foreach (int x in ChunkData.CoordsWithPadding)
        {
            foreach (int y in ChunkData.CoordsWithPadding)
            {
                foreach (int z in ChunkData.CoordsWithPadding)
                {
                    Vector3I inA = new Vector3I(x, y, z);
                    Vector3I inB = inA - chunksFromAToB * ChunkData.ChunkSize;
                    if (ChunkData.AreCoordsOutOfBounds(inB))
                        continue;
                    if (PlantToAir(a.GetBlock(inA)) != PlantToAir(b.GetBlock(inB)))
                    {
                        count += 1;
                    }
                }
            }
        }
        return count;
    }

    private int PlantToAir(int blockId) =>
        BlockRegistry.GetType(blockId).Shape == BlockShape.Cross ? BlockRegistry.AirId : blockId;

    private List<Vector2I> FindTrunkColumns(TreePlacer trees, Vector3I chunkStart, List<NodePlacer.NodePlan> nodes)
    {
        List<Vector2I> trunks = [];
        List<int> layersWithTrees = [.. Enumerable.Range(3, 9 - 3)];
        foreach (int layer in layersWithTrees)
        {
            Vector3I layerStart = new Vector3I(chunkStart.X, layer * ChunkData.ChunkSize, chunkStart.Z);
            byte[] air = new byte[ChunkData.DataBlockCount];
            ChunkCanvas canvas = new(air, ChunkData.ChunkBlockCount);
            trees.Draw(canvas, layerStart, trees.PlanTreesNearChunk(new Vector2I(chunkStart.X, chunkStart.Z), nodes));
            int index = Array.IndexOf(canvas.Blocks, (byte)BlockRegistry.LogId);
            while (index >= 0)
            {
                Vector2I local = new Vector2I(index / ChunkData.StrideX % ChunkData.DataSize, index / ChunkData.StrideZ) - Vector2I.One;
                Vector2I column = local + new Vector2I(chunkStart.X, chunkStart.Z);
                if (!trunks.Contains(column))
                {
                    trunks.Add(column);
                }
                index = Array.IndexOf(canvas.Blocks, (byte)BlockRegistry.LogId, index + 1);
            }
        }
        return trunks;
    }

    [TestCase]
    public void RichNodesAreNeverImpureAndOfEveryKind()
    {
        NodePlacer placer = Placer(1);
        RandomNumberGenerator rng = new();
        rng.Seed = 1;
        Dictionary<StringName, bool> kinds = [];
        int pureCount = 0;
        for (int rollIndex = 0; rollIndex < 500; rollIndex++)
        {
            ResourceNodeType nodeType = NodeType(placer.PlanRichNode(Vector3I.Zero, rng));
            kinds[nodeType.Kind] = true;
            AssertThat(nodeType.Purity).IsNotEqual(NodePurity.Impure);
            if (nodeType.Purity == NodePurity.Pure)
            {
                pureCount += 1;
            }
        }
        AssertThat(kinds.Keys).ContainsExactlyInAnyOrder("coal", "copper", "iron", "limestone");
        AssertThat(pureCount / 500.0).IsEqualApprox(NodePlacer.RichPureChance, 0.07);
    }
}
