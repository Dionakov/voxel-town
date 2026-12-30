using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class WorkTaskTest
{
    [TestCase("flour", "1 in 30 s")]
    [TestCase("wheat", "ripe again in 5 min")]
    [TestCase("apples", "ripe again in 10 min")]
    [TestCase("logs", "")]
    public void SaysHowLongTheGoodsTake(string task, string expected) =>
        AssertThat(GD.Load<WorkTask>($"res://town/work/data/{task}.tres").DescribeTime(recipe => recipe.Improves == null)).IsEqual(expected);
}
