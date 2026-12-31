using System;
using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class NodePlacerTest
{
    private static readonly int[] Seeds = [0, 1, 42, 3293283, 987654321, -1];
    private const int SampleCellsPerSide = 60;

    [TestCase]
    public void StartersAreOresAndStoneNearTheCenter()
    {
        for (int noiseSeed = 0; noiseSeed < 100; noiseSeed++)
        {
            IReadOnlyList<NodePlan> starters = Placer(noiseSeed).GetStarters();
            List<StringName> kinds = [];
            foreach (NodePlan starter in starters)
            {
                ResourceNodeType nodeType = NodeType(starter);
                kinds.Add(nodeType.Kind);
                (double nearest, double farthest) = nodeType.Kind == "stone" ? (20.0, 40.0) : (30.0, 80.0);
                AssertThat(nodeType.Purity).AppendFailureMessage($"seed {noiseSeed}").IsNotEqual(NodePurity.Pure);
                foreach (Vector3I cell in NodeFootprint.GetCells(starter.Anchor))
                {
                    AssertThat((double)new Vector2(cell.X, cell.Z).Length()).AppendFailureMessage($"seed {noiseSeed}").IsBetween(nearest, farthest);
                }
            }
            AssertThat(kinds).ContainsExactlyInAnyOrder("iron", "iron", "coal", "stone");
        }
    }

    [TestCase]
    public void StartersAreNotUnderWater()
    {
        for (int noiseSeed = 0; noiseSeed < 100; noiseSeed++)
        {
            TerrainShape shape = new(noiseSeed, TestContent.World.Biomes);
            foreach (NodePlan starter in Placer(noiseSeed).GetStarters())
            {
                AssertThat(shape.GetSurfaceHeight(starter.Anchor.X, starter.Anchor.Z))
                    .AppendFailureMessage($"seed {noiseSeed}").IsGreaterEqual(Terrain.WaterLevel);
            }
        }
    }

    [TestCase]
    public void StarterOresAreSpreadAroundTheCenter()
    {
        const double roundingDegrees = 3.0;
        for (int noiseSeed = 0; noiseSeed < 100; noiseSeed++)
        {
            List<NodePlan> starters = Placer(noiseSeed).GetStarters().Where(starter => NodeType(starter).Kind != "stone").ToList();
            for (int index = 0; index < starters.Count; index++)
            {
                double angle = ((Vector2)starters[index].Column).Angle();
                double nextAngle = ((Vector2)starters[(index + 1) % starters.Count].Column).Angle();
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
            List<NodePlan> nodes = [.. PlanSquareOfCellsAroundCenter(placer, 12), .. placer.GetStarters()];
            for (int index = 0; index < nodes.Count; index++)
            {
                for (int other = index + 1; other < nodes.Count; other++)
                {
                    AssertThat((double)nodes[index].Column.DistanceTo(nodes[other].Column))
                        .AppendFailureMessage($"seed {noiseSeed}").IsGreaterEqual(8.0);
                }
            }
        }
    }

    [TestCase]
    public void AThirdOfTheCellsHaveANode()
    {
        IReadOnlyList<NodePlan> nodes = PlanSquareOfCellsAroundCenter(Placer(42), SampleCellsPerSide);
        AssertThat(nodes.Count / (double)(SampleCellsPerSide * SampleCellsPerSide)).IsBetween(0.32, 0.38);
    }

    [TestCase]
    public void CopperReplacesIronInTheRedCanyonAndTheMesa()
    {
        TerrainShape shape = new(42, TestContent.World.Biomes);
        ILookup<bool, StringName> kinds = PlanSquareOfCellsAroundCenter(new NodePlacer(42, shape), SampleCellsPerSide)
            .ToLookup(node => shape.GetBiome(node.Column.X, node.Column.Y).Name is "Red canyon" or "Mesa", node => NodeType(node).Kind);
        AssertShares(kinds[true], "copper");
        AssertShares(kinds[false], "iron");

        // Half the nodes are of that metal, and the others are coal or stone.
        void AssertShares(IEnumerable<StringName> found, string metal)
        {
            Dictionary<StringName, int> countByKind = found.CountBy(kind => kind).ToDictionary();
            AssertThat(countByKind.Keys).ContainsExactlyInAnyOrder("coal", metal, "stone");
            AssertThat(countByKind[metal] / (double)countByKind.Values.Sum()).AppendFailureMessage(metal).IsBetween(0.4, 0.6);
        }
    }

    [TestCase]
    public void EveryBiomeHasCoalStoneAndOneMetal()
    {
        foreach (BiomeDefinition biome in TestContent.World.Biomes.All)
        {
            string metal = biome.Name is "Red canyon" or "Mesa" ? "copper" : "iron";
            AssertThat(biome.WeightByNodeKind).AppendFailureMessage(biome.Name)
                .IsEqual(new Godot.Collections.Dictionary<StringName, int> { ["coal"] = 25, [metal] = 50, ["stone"] = 25 });
        }
    }

    [TestCase(0.0, new[] { 50.0f, 40.0f, 10.0f })]
    [TestCase(500.0, new[] { 35.0f, 42.5f, 22.5f })]
    [TestCase(1000.0, new[] { 20.0f, 45.0f, 35.0f })]
    [TestCase(5000.0, new[] { 20.0f, 45.0f, 35.0f })]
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

    [TestCase(new[] { 0, 0, 0, 0 }, 0)]
    [TestCase(new[] { 1, 0, 0, 0 }, 0)]
    [TestCase(new[] { 2, 5, 1, 0 }, 2)] // first flat enough, not flattest
    [TestCase(new[] { 4, 3, 2, 6 }, 2)]
    [TestCase(new[] { 3, 2, 2, 3 }, 1)]
    public void PickSpotAvoidsSteepGround(int[] risePerSpot, int expected)
    {
        const int blocksBetweenSpots = 10;
        List<Vector2I> spots = [];
        for (int index = 0; index < risePerSpot.Length; index++)
        {
            spots.Add(new Vector2I(index * blocksBetweenSpots, 0));
        }
        AssertThat(NodePlacer.PickFirstFlatOrFlattestSpot(spots, GetHeight)).IsEqual(spots[expected]);

        int GetHeight(int x, int z)
        {
            int spotIndex = Mathf.FloorToInt(x / (double)blocksBetweenSpots);
            bool isSecondColumn = x % blocksBetweenSpots == 1;
            return 70 + (isSecondColumn ? risePerSpot[spotIndex] : 0);
        }
    }

    [TestCase]
    public void TheGroundRarelyBuriesABoulder()
    {
        TerrainShape shape = new(42, TestContent.World.Biomes);
        IReadOnlyList<NodePlan> nodes = PlanSquareOfCellsAroundCenter(new NodePlacer(42, shape), SampleCellsPerSide);
        int buriedCount = 0;
        foreach (NodePlan node in nodes)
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
        foreach (int noiseSeed in new[] { 42, 3293283 })
        {
            TerrainGenerator generator = new(noiseSeed, TestContent.World);
            foreach (NodePlan starter in Placer(noiseSeed).GetStarters())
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
            List<NodePlan> nodes = [.. PlanSquareOfCellsAroundCenter(placer, 4), .. placer.GetStarters()];
            foreach (NodePlan node in nodes)
            {
                int listedCount = 0;
                Dictionary<Vector3I, ChunkData> chunks = [];
                foreach (Vector3I cell in NodeFootprint.GetCells(node.Anchor))
                {
                    Vector3I chunkPosition = WorldCoords.BlockToChunk(cell);
                    if (!chunks.TryGetValue(chunkPosition, out ChunkData? chunk))
                    {
                        chunk = generator.Generate(chunkPosition);
                        chunks[chunkPosition] = chunk;
                        listedCount += chunk.NodeAnchors.Count(value => value == node.Anchor - WorldCoords.ChunkToBlock(chunkPosition));
                    }
                    BlockId expectedId = cell == node.Anchor ? node.BlockId : BlockId.NodeFiller;
                    AssertThat(chunk.GetBlock(WorldCoords.BlockToLocal(cell))).IsEqual(expectedId);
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
            TreePlacer trees = new(noiseSeed, shape, []);
            foreach (NodePlan node in PlanSquareOfCellsAroundCenter(placer, 6))
            {
                Vector3I chunkStart = WorldCoords.ChunkToBlock(WorldCoords.BlockToChunk(node.Anchor));
                IReadOnlyList<NodePlan> nodes = placer.PlanNodesNearChunk(new Vector2I(chunkStart.X, chunkStart.Z), TreePlacer.Reach + TreePlacer.NodeClearance);
                List<Vector2I> trunks = FindTrunkColumns(trees, chunkStart, nodes);
                foreach (Vector2I trunk in FindTrunkColumns(trees, chunkStart, []))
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
        NodePlan node = new(new Vector3I(10, 64, 20), BlockId.Air);
        AssertThat(node.IsFootprintWithin(3, new Vector2I(7, 17))).IsTrue();
        AssertThat(node.IsFootprintWithin(3, new Vector2I(6, 20))).IsFalse();
        AssertThat(node.IsFootprintWithin(3, new Vector2I(14, 24))).IsTrue();
        AssertThat(node.IsFootprintWithin(3, new Vector2I(15, 20))).IsFalse();
    }

    [TestCase]
    public void FindNearestMatchesAFullSearch()
    {
        NodePlacer placer = Placer(42);
        List<NodePlan> nodes = [.. PlanSquareOfCellsAroundCenter(placer, 40), .. placer.GetStarters()];
        foreach (Vector2I column in new Vector2I[] { new(6, 6), new(-300, 120), new(410, -388) })
        {
            double smallestDistance = double.PositiveInfinity;
            foreach (NodePlan node in nodes)
            {
                smallestDistance = Mathf.Min(smallestDistance, node.Column.DistanceTo(column));
            }
            AssertThat((double)placer.FindNearest(column).Column.DistanceTo(column)).IsEqual(smallestDistance);
        }
    }

    [TestCase]
    public void SavedEditsOnANodeAreDroppedAndOthersStay()
    {
        NodePlan node = Placer(42).GetStarters()[0];
        Vector3I chunkPosition = WorldCoords.BlockToChunk(node.Anchor);
        Vector3I onNode = WorldCoords.BlockToLocal(node.Anchor);
        Vector3I beside = new(Mathf.PosMod(onNode.X + 8, 16), onNode.Y, onNode.Z);
        WorldEdits edits = WorldEdits.None
            .With(chunkPosition, onNode, BlockId.Air)
            .With(chunkPosition, beside, BlockId.Log);
        ChunkData data = edits.ApplyTo(new TerrainGenerator(42, TestContent.World).Generate(chunkPosition), chunkPosition);
        AssertThat(data.GetBlock(onNode)).IsEqual(node.BlockId);
        AssertThat(data.GetBlock(beside)).IsEqual(BlockId.Log);
    }

    private static NodePlacer Placer(int noiseSeed) => new(noiseSeed, new TerrainShape(noiseSeed, TestContent.World.Biomes));

    private static ResourceNodeType NodeType(NodePlan node) => BlockRegistry.GetType(node.BlockId).ResourceNode!;

    private static List<NodePlan> PlanSquareOfCellsAroundCenter(NodePlacer placer, int cellsPerSide)
    {
        List<NodePlan> nodes = [];
        int first = -Mathf.FloorToInt(cellsPerSide / 2.0);
        for (int cellZ = first; cellZ < first + cellsPerSide; cellZ++)
        {
            for (int cellX = first; cellX < first + cellsPerSide; cellX++)
            {
                NodePlan? node = placer.PlanNodeOrNull(new Vector2I(cellX, cellZ));
                if (node != null)
                {
                    nodes.Add(node);
                }
            }
        }
        return nodes;
    }

    private static List<Vector3I> OffsetsAround()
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
    private static int CountMismatches(ChunkData a, ChunkData b, Vector3I chunksFromAToB)
    {
        int count = 0;
        foreach (int x in ChunkData.CoordsWithPadding)
        {
            foreach (int y in ChunkData.CoordsWithPadding)
            {
                foreach (int z in ChunkData.CoordsWithPadding)
                {
                    Vector3I inA = new(x, y, z);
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

    private static BlockId PlantToAir(BlockId blockId) =>
        BlockRegistry.GetType(blockId).Shape == BlockShape.Cross ? BlockId.Air : blockId;

    private static List<Vector2I> FindTrunkColumns(TreePlacer trees, Vector3I chunkStart, IReadOnlyList<NodePlan> nodes)
    {
        List<Vector2I> trunks = [];
        List<int> layersWithTrees = [.. Enumerable.Range(3, 9 - 3)];
        foreach (int layer in layersWithTrees)
        {
            Vector3I layerStart = new(chunkStart.X, layer * ChunkData.ChunkSize, chunkStart.Z);
            BlockId[] air = new BlockId[ChunkData.DataBlockCount];
            ChunkCanvas canvas = new(air, ChunkData.ChunkBlockCount);
            trees.Draw(canvas, layerStart, trees.PlanTreesNearChunk(new Vector2I(chunkStart.X, chunkStart.Z), nodes, [], []));
            int index = Array.IndexOf(canvas.Blocks, BlockId.Log);
            while (index >= 0)
            {
                Vector2I local = new Vector2I(index / ChunkData.StrideX % ChunkData.DataSize, index / ChunkData.StrideZ) - Vector2I.One;
                Vector2I column = local + new Vector2I(chunkStart.X, chunkStart.Z);
                if (!trunks.Contains(column))
                {
                    trunks.Add(column);
                }
                index = Array.IndexOf(canvas.Blocks, BlockId.Log, index + 1);
            }
        }
        return trunks;
    }

    [TestCase]
    public void RichNodesAreNeverImpureAndFitTheBiome()
    {
        NodePlacer placer = Placer(1);
        SeededRandom rng = new(1);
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
        AssertThat(kinds.Keys).ContainsExactlyInAnyOrder("coal", "iron", "stone");
        AssertThat(pureCount / 500.0).IsEqualApprox(NodePlacer.RichPureChance, 0.07);
    }
}
