using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public partial class ChunkCanvasTest
{
    public static readonly Vector3I Inside = new Vector3I(5, 5, 5);
    public static readonly Vector3I InPadding = new Vector3I(-1, 5, 5);

    private ChunkCanvas _canvas = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _canvas = new ChunkCanvas([.. ChunkData.FilledWith(BlockId.Air).Blocks], ChunkData.ChunkBlockCount);
    }

    [TestCase]
    public void CountsTheAirOfTheChunkButNotOfThePadding()
    {
        _canvas.PutOverAir(Inside, BlockId.Stone);
        _canvas.PutOverAir(InPadding, BlockId.Stone);
        AssertThat(_canvas.GetBlock(InPadding)).IsEqual(BlockId.Stone);
        AssertThat(_canvas.AirCount).IsEqual(ChunkData.ChunkBlockCount - 1);
    }

    [TestCase]
    public void PutOverAirKeepsSolidGround()
    {
        _canvas.PutOverAir(Inside, BlockId.Stone);
        _canvas.PutOverAir(Inside, BlockId.Log);
        AssertThat(_canvas.GetBlock(Inside)).IsEqual(BlockId.Stone);
    }

    [TestCase]
    public void ATrunkGoesThroughLeavesButLeavesDontCoverATrunk()
    {
        _canvas.PutOverAir(Inside, BlockId.Leaves);
        _canvas.PutOverAir(Inside, BlockId.Log);
        AssertThat(_canvas.GetBlock(Inside)).IsEqual(BlockId.Log);
        _canvas.PutOverAir(Inside, BlockId.Leaves);
        AssertThat(_canvas.GetBlock(Inside)).IsEqual(BlockId.Log);
    }

    [TestCase]
    public void AnOpaqueBlockReplacesAnySeeThroughOne()
    {
        BlockId tallGrassId = BlockRegistry.GetByKey("tall_grass").Id;
        _canvas.PutOverAir(Inside, tallGrassId);
        _canvas.PutOverAir(Inside, BlockId.Leaves);
        AssertThat(_canvas.GetBlock(Inside)).IsEqual(tallGrassId);
        _canvas.PutOverAir(Inside, BlockId.Stone);
        AssertThat(_canvas.GetBlock(Inside)).IsEqual(BlockId.Stone);
    }

    [TestCase]
    public void ReplaceRockChangesOpaqueBlocksOnly()
    {
        _canvas.ReplaceRock(Inside, BlockId.Stone);
        AssertThat(_canvas.GetBlock(Inside)).IsEqual(BlockId.Air);
        _canvas.PutOverAir(Inside, BlockId.Dirt);
        _canvas.ReplaceRock(Inside, BlockId.Stone);
        AssertThat(_canvas.GetBlock(Inside)).IsEqual(BlockId.Stone);
    }

    [TestCase]
    public void ReplaceRockKeepsResourceNodes()
    {
        _canvas.ForcePut(Inside, BlockId.NodeFiller);
        _canvas.ReplaceRock(Inside, BlockId.Stone);
        AssertThat(_canvas.GetBlock(Inside)).IsEqual(BlockId.NodeFiller);
    }

    [TestCase]
    public void WritesOutsideTheStoredBlocksAreDropped()
    {
        _canvas.PutOverAir(new Vector3I(17, 5, 5), BlockId.Stone);
        AssertThat(_canvas.AirCount).IsEqual(ChunkData.ChunkBlockCount);
    }

    [TestCase]
    public void DigLeavesAirAndCountsItButKeepsResourceNodes()
    {
        _canvas.PutOverAir(Inside, BlockId.Stone);
        _canvas.Dig(Inside);
        _canvas.Dig(Inside);
        AssertThat(_canvas.GetBlock(Inside)).IsEqual(BlockId.Air);
        AssertThat(_canvas.AirCount).IsEqual(ChunkData.ChunkBlockCount);
        _canvas.ForcePut(Inside, BlockId.NodeFiller);
        _canvas.Dig(Inside);
        AssertThat(_canvas.GetBlock(Inside)).IsEqual(BlockId.NodeFiller);
    }

    [TestCase]
    public void ReplaceWritesBlocksOrAirButKeepsResourceNodes()
    {
        _canvas.Replace(Inside, BlockId.Stone);
        AssertThat(_canvas.GetBlock(Inside)).IsEqual(BlockId.Stone);
        _canvas.Replace(Inside, BlockId.Air);
        AssertThat(_canvas.GetBlock(Inside)).IsEqual(BlockId.Air);
        AssertThat(_canvas.AirCount).IsEqual(ChunkData.ChunkBlockCount);
        _canvas.ForcePut(Inside, BlockId.NodeFiller);
        _canvas.Replace(Inside, BlockId.Stone);
        AssertThat(_canvas.GetBlock(Inside)).IsEqual(BlockId.NodeFiller);
    }
}
