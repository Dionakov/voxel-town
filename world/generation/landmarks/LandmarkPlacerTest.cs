using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class LandmarkPlacerTest
{
    private static readonly int[] Seeds = [1, 42, 3293283];
    /// <summary>Far enough to cross every biome with one of the seeds.</summary>
    private const int CellsAround = 16;

    [TestCase]
    public void LandmarksStayWithinTheirReach()
    {
        foreach (int noiseSeed in Seeds)
        {
            foreach (LandmarkPlan plan in FindLandmarks(noiseSeed))
            {
                foreach (Vector3I block in plan.Blocks.Keys)
                {
                    Vector3I offset = (block - plan.Origin).Abs();
                    AssertThat(Mathf.Max(offset.X, offset.Z)).AppendFailureMessage($"{plan.Landmark.Name}, seed {noiseSeed}").IsLessEqual(plan.Landmark.Reach);
                }
            }
        }
    }

    [TestCase]
    public void LandmarksFitUnderTheTopOfTheWorld()
    {
        foreach (int noiseSeed in Seeds)
        {
            foreach (LandmarkPlan plan in FindLandmarks(noiseSeed))
            {
                foreach (Vector3I block in plan.Blocks.Keys)
                {
                    AssertThat(block.Y).AppendFailureMessage(plan.Landmark.Name).IsBetween(0, World.WorldHeight * ChunkData.ChunkSize - 1);
                }
            }
        }
    }

    [TestCase]
    public void PeopleLeftAChestWhereverTheyBuilt()
    {
        BlockId chest = BlockRegistry.GetByKey(OldChests.BlockKey).Id;
        foreach (LandmarkPlan plan in Seeds.SelectMany(FindLandmarks))
        {
            List<Vector3I> chests = plan.Blocks.Where(entry => entry.Value == chest).Select(entry => entry.Key).ToList();
            AssertThat(chests.Count).AppendFailureMessage($"{plan.Landmark.Name} at {plan.Origin}").IsEqual(plan.Landmark.IsBuiltByPeople ? 1 : 0);
            AssertThat(chests.All(cell => !plan.Blocks.TryGetValue(cell + Vector3I.Up, out BlockId above) || above == BlockId.Air)).AppendFailureMessage(plan.Landmark.Name).IsTrue();
        }
    }

    [TestCase]
    public void RuinsAreListedFromNearToFar()
    {
        Vector2I column = new(300, -200);
        List<LandmarkPlan> ruins = CreatePlacer(Seeds[0]).ListRuins(column, cellsAround: 2).ToList();
        AssertThat(ruins.Count).IsGreater(1);
        AssertThat(ruins.All(ruin => ruin.OldChest != null)).IsTrue();
        AssertThat(ruins.Zip(ruins.Skip(1)).All(pair => (pair.First.Column - column).LengthSquared() <= (pair.Second.Column - column).LengthSquared())).IsTrue();
    }

    [TestCase]
    public void SomeRuinsCanComeFirst()
    {
        LandmarkPlacer placer = CreatePlacer(Seeds[0]);
        LandmarkPlan farthest = placer.ListRuins(Vector2I.Zero, cellsAround: 2).Last();
        LandmarkPlan first = placer.ListRuins(Vector2I.Zero, cellsAround: 2, comesFirst: ruin => ruin.Column == farthest.Column).First();
        AssertThat(first).IsEqual(farthest);
    }

    [TestCase]
    public void EveryLandmarkCanBeFound()
    {
        Dictionary<string, bool> found = [];
        foreach (int noiseSeed in Seeds)
        {
            foreach (LandmarkPlan plan in FindLandmarks(noiseSeed))
            {
                found[plan.Landmark.Name] = true;
            }
        }
        foreach (Landmark landmark in TestContent.World.Landmarks)
        {
            AssertThat(found.ContainsKey(landmark.Name)).AppendFailureMessage(landmark.Name).IsTrue();
        }
    }

    [TestCase]
    public void LandmarksNameRealBiomes()
    {
        List<string> names = TestContent.World.Biomes.All.Select(biome => biome.Name).ToList();
        foreach (Landmark landmark in TestContent.World.Landmarks)
        {
            AssertThat(landmark.Biomes.Any(names.Contains))
                .AppendFailureMessage(landmark.Name).IsTrue();
        }
    }

    private static LandmarkPlacer CreatePlacer(int noiseSeed)
    {
        TerrainShape shape = new(noiseSeed, TestContent.World.Biomes);
        return new LandmarkPlacer(noiseSeed, shape, new NodePlacer(noiseSeed, shape), TestContent.World.Landmarks);
    }

    private static List<LandmarkPlan> FindLandmarks(int noiseSeed)
    {
        LandmarkPlacer placer = CreatePlacer(noiseSeed);
        List<LandmarkPlan> landmarks = [];
        for (int cellZ = -CellsAround; cellZ < CellsAround + 1; cellZ++)
        {
            for (int cellX = -CellsAround; cellX < CellsAround + 1; cellX++)
            {
                LandmarkPlan? plan = placer.GetLandmarkOrNull(new Vector2I(cellX, cellZ));
                if (plan != null)
                {
                    landmarks.Add(plan);
                }
            }
        }
        return landmarks;
    }

    [TestCase]
    public void TheOreOfALandmarkIsWholeInTheWorld()
    {
        TerrainGenerator generator = new(42, TestContent.World);
        int anchorCount = 0;
        foreach (LandmarkPlan plan in FindLandmarks(42))
        {
            foreach (Vector3I anchor in plan.NodeAnchors)
            {
                anchorCount += 1;
                ChunkData chunk = generator.Generate(WorldCoords.BlockToChunk(anchor));
                AssertThat(chunk.NodeAnchors).AppendFailureMessage(plan.Landmark.Name).Contains(WorldCoords.BlockToLocal(anchor));
                foreach (Vector3I cell in NodeFootprint.GetCells(anchor))
                {
                    BlockId blockId = generator.Generate(WorldCoords.BlockToChunk(cell)).GetBlock(WorldCoords.BlockToLocal(cell));
                    AssertThat(BlockRegistry.IsNodePart(blockId)).AppendFailureMessage($"{plan.Landmark.Name}, {cell}").IsTrue();
                }
            }
        }
        AssertThat(anchorCount).IsGreater(0);
    }

    [TestCase]
    public void ALandmarkIsFoundFromItsCenterToItsReach()
    {
        TerrainShape shape = new(42, TestContent.World.Biomes);
        LandmarkPlacer placer = new(42, shape, new NodePlacer(42, shape), TestContent.World.Landmarks);
        foreach (LandmarkPlan plan in FindLandmarks(42))
        {
            Vector2I center = new(plan.Origin.X, plan.Origin.Z);
            AssertThat(placer.FindAt(center)).AppendFailureMessage(plan.Landmark.Name).IsNotNull();
            LandmarkPlan? outside = placer.FindAt(center + Vector2I.Right * (plan.Landmark.Reach + 1));
            AssertThat(outside != null && outside.Origin == plan.Origin).AppendFailureMessage(plan.Landmark.Name).IsFalse();
        }
    }
}
