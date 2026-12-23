using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public partial class BlockBreakerTest
{
    public const double Tick = 1.0 / 60.0;

    [TestCase("node_iron_impure", "stone_pickaxe", 15)]
    [TestCase("node_iron_normal", "stone_pickaxe", 30)]
    [TestCase("node_iron_pure", "stone_pickaxe", 60)]
    [TestCase("node_iron_pure", "steel_pickaxe", 120)]
    public void NodeCyclesPerMinute(string blockKey, string itemId, int expected)
    {
        foreach (double tick in new double[] { Tick, 0.07 })
        {
            BlockBreaker breaker = new();
            int cycles = 0;
            int stepsPastOneMinute = Mathf.CeilToInt(60.0 / tick + 0.5);
            for (int step = 0; step < stepsPastOneMinute; step++)
            {
                if (breaker.Update(tick, Vector3I.Zero, BlockRegistry.GetByKey(blockKey), TestContent.Items.Find(itemId).Tool))
                {
                    cycles += 1;
                    breaker.StartNextCycle();
                }
            }
            AssertThat(cycles).AppendFailureMessage($"tick {tick:F3} s").IsEqual(expected);
        }
    }

    [TestCase]
    public void ChangingTargetStartsOver()
    {
        BlockBreaker breaker = new();
        BlockType node = BlockRegistry.GetByKey("node_iron_normal");
        ToolStats pickaxe = TestContent.Items.Find("stone_pickaxe").Tool;
        breaker.Update(1.0, Vector3I.Zero, node, pickaxe);
        AssertThat(breaker.GetProgressRatio()).IsEqualApprox(0.5, 0.001);
        breaker.Update(0.5, Vector3I.One, node, pickaxe);
        AssertThat(breaker.GetProgressRatio()).IsEqualApprox(0.25, 0.001);
    }
}
