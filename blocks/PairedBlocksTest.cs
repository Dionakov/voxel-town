using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class PairedBlocksTest
{
    private static readonly Vector3I Position = new(4, 1, -7);

    [TestCase(0, 0, -1)]
    [TestCase(1, 1, 0)]
    [TestCase(2, 0, 1)]
    [TestCase(3, -1, 0)]
    public void ThePillowIsInFrontOfTheOtherHalf(int turns, int x, int z)
    {
        BlockSketch blocks = new();
        BlockType bed = BlockRegistry.GetTurned(BlockRegistry.GetByKey("bed"), turns);
        AssertThat(PairedBlocks.Place(blocks, Position, bed)).IsTrue();
        Vector3I pillow = Position + new Vector3I(x, 0, z);
        BlockType head = BlockRegistry.GetType(blocks.GetBlock(pillow));
        AssertThat(head.Key.ToString()).IsEqual("bed_head");
        AssertThat(head.Turns).IsEqual(turns);
        AssertThat(PairedBlocks.FindOtherHalf(pillow, head)).IsEqual(Position);
        AssertThat(PairedBlocks.FindFirstHalf(pillow, head)).IsEqual(Position);
        AssertThat(PairedBlocks.FindFirstHalf(Position, bed)).IsEqual(Position);
    }

    [TestCase(0, 1, 0)]
    [TestCase(1, 0, 1)]
    [TestCase(2, -1, 0)]
    [TestCase(3, 0, -1)]
    public void AWorkstationIsWide(int turns, int x, int z)
    {
        BlockType bench = BlockRegistry.GetTurned(BlockRegistry.GetByKey("carpentry_bench"), turns);
        AssertThat(PairedBlocks.FindOtherHalf(Position, bench)).IsEqual(Position + new Vector3I(x, 0, z));
    }

    [TestCase]
    public void TheHalvesOfEveryPairBelongTogether()
    {
        foreach (BlockType type in BlockRegistry.BlockTypes)
        {
            if (type.OtherHalf.IsEmpty)
                continue;
            BlockType other = PairedBlocks.GetOtherType(type);
            AssertThat(PairedBlocks.GetOtherType(other)).AppendFailureMessage(type.Name).IsSame(type);
            AssertThat(other.IsSecondHalf).AppendFailureMessage(type.Name).IsEqual(!type.IsSecondHalf);
            AssertThat(other.Facing).AppendFailureMessage(type.Name).IsEqual(type.Facing);
        }
    }
}
