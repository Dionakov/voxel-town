using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class StarterTreesTest
{
    [TestCase]
    public void EveryWorldHasTwoAppleTreesNearTheStart()
    {
        for (int noiseSeed = 0; noiseSeed < 200; noiseSeed++)
        {
            TerrainShape shape = new(noiseSeed, TestContent.World.Biomes);
            IReadOnlyList<TreePlan> trees = StarterTrees.Plan(noiseSeed, shape, new NodePlacer(noiseSeed, shape));
            AssertThat(trees.Count).AppendFailureMessage($"seed {noiseSeed}").IsEqual(2);
            foreach (TreePlan tree in trees)
            {
                AssertThat((double)((Vector2)tree.Column).Length()).AppendFailureMessage($"seed {noiseSeed}").IsLess(30.0);
                AssertThat(tree.Base.Y).AppendFailureMessage($"seed {noiseSeed}").IsGreater(Terrain.WaterLevel);
            }
        }
    }

    [TestCase]
    public void TheyStandInTheWorldWithTheirApples()
    {
        BlockId apples = BlockRegistry.GetByKey("apple_leaves").Id;
        foreach (int noiseSeed in new[] { 0, 1, 42, 3293283 })
        {
            TerrainShape shape = new(noiseSeed, TestContent.World.Biomes);
            TerrainGenerator generator = new(noiseSeed, TestContent.World);
            foreach (TreePlan tree in StarterTrees.Plan(noiseSeed, shape, new NodePlacer(noiseSeed, shape)))
            {
                Vector3I[] canopy = BlockSketch.ListBox(tree.Base + new Vector3I(-2, tree.TrunkHeight - 2, -2), tree.Base + new Vector3I(2, tree.TrunkHeight, 2)).ToArray();
                int appleCount = canopy.Count(cell => generator.Generate(WorldCoords.BlockToChunk(cell)).GetBlock(WorldCoords.BlockToLocal(cell)) == apples);
                AssertThat(appleCount).AppendFailureMessage($"seed {noiseSeed}").IsGreater(20);
            }
        }
    }
}
