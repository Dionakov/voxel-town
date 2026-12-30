using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class BlockSoundsTest
{
    [Before]
    public void Before() => BlockRegistry.EnsureLoaded();

    [TestCase("planks", "step_wood")]
    [TestCase("stone", "step_stone")]
    [TestCase("grass", "step_grass")]
    [TestCase("sand", "step_grass")]
    public void AStepSoundsLikeTheGround(string ground, string sound) =>
        AssertThat(BlockSounds.GetStep(BlockRegistry.GetByKey(ground)).ResourcePath).IsEqual($"res://sounds/{sound}.tres");

    [TestCase("log", "hit_wood")]
    [TestCase("node_iron_pure", "hit_stone")]
    [TestCase("dirt", "hit_soil")]
    [TestCase("ripe_wheat", "hit_plant")]
    [TestCase("anvil", "hit_metal")]
    public void WorkSoundsLikeTheBlock(string block, string sound) =>
        AssertThat(BlockSounds.GetHit(BlockRegistry.GetByKey(block)).ResourcePath).IsEqual($"res://sounds/{sound}.tres");
}
