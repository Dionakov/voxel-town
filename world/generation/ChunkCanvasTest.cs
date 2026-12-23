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
        _canvas = new ChunkCanvas([.. ChunkData.FilledWith(BlockRegistry.AirId).Blocks], ChunkData.ChunkBlockCount);
    }

    [TestCase]
    public void CountsTheAirOfTheChunkButNotOfThePadding()
    {
        _canvas.PutOverAir(Inside, BlockRegistry.StoneId);
        _canvas.PutOverAir(InPadding, BlockRegistry.StoneId);
        AssertThat(_canvas.GetBlock(InPadding)).IsEqual(BlockRegistry.StoneId);
        AssertThat(_canvas.AirCount).IsEqual(ChunkData.ChunkBlockCount - 1);
    }

    [TestCase]
    public void PutOverAirKeepsSolidGround()
    {
        _canvas.PutOverAir(Inside, BlockRegistry.StoneId);
        _canvas.PutOverAir(Inside, BlockRegistry.LogId);
        AssertThat(_canvas.GetBlock(Inside)).IsEqual(BlockRegistry.StoneId);
    }

    [TestCase]
    public void ATrunkGoesThroughLeavesButLeavesDontCoverATrunk()
    {
        _canvas.PutOverAir(Inside, BlockRegistry.LeavesId);
        _canvas.PutOverAir(Inside, BlockRegistry.LogId);
        AssertThat(_canvas.GetBlock(Inside)).IsEqual(BlockRegistry.LogId);
        _canvas.PutOverAir(Inside, BlockRegistry.LeavesId);
        AssertThat(_canvas.GetBlock(Inside)).IsEqual(BlockRegistry.LogId);
    }

    [TestCase]
    public void AnOpaqueBlockReplacesAnySeeThroughOne()
    {
        int tallGrassId = BlockRegistry.GetByKey("tall_grass").Id;
        _canvas.PutOverAir(Inside, tallGrassId);
        _canvas.PutOverAir(Inside, BlockRegistry.LeavesId);
        AssertThat(_canvas.GetBlock(Inside)).IsEqual(tallGrassId);
        _canvas.PutOverAir(Inside, BlockRegistry.StoneId);
        AssertThat(_canvas.GetBlock(Inside)).IsEqual(BlockRegistry.StoneId);
    }

    [TestCase]
    public void ReplaceRockChangesOpaqueBlocksOnly()
    {
        _canvas.ReplaceRock(Inside, BlockRegistry.StoneId);
        AssertThat(_canvas.GetBlock(Inside)).IsEqual(BlockRegistry.AirId);
        _canvas.PutOverAir(Inside, BlockRegistry.DirtId);
        _canvas.ReplaceRock(Inside, BlockRegistry.StoneId);
        AssertThat(_canvas.GetBlock(Inside)).IsEqual(BlockRegistry.StoneId);
    }

    [TestCase]
    public void ReplaceRockKeepsResourceNodes()
    {
        _canvas.ForcePut(Inside, BlockRegistry.NodeFillerId);
        _canvas.ReplaceRock(Inside, BlockRegistry.StoneId);
        AssertThat(_canvas.GetBlock(Inside)).IsEqual(BlockRegistry.NodeFillerId);
    }

    [TestCase]
    public void WritesOutsideTheStoredBlocksAreDropped()
    {
        _canvas.PutOverAir(new Vector3I(17, 5, 5), BlockRegistry.StoneId);
        AssertThat(_canvas.AirCount).IsEqual(ChunkData.ChunkBlockCount);
    }

    [TestCase]
    public void DigLeavesAirAndCountsItButKeepsResourceNodes()
    {
        _canvas.PutOverAir(Inside, BlockRegistry.StoneId);
        _canvas.Dig(Inside);
        _canvas.Dig(Inside);
        AssertThat(_canvas.GetBlock(Inside)).IsEqual(BlockRegistry.AirId);
        AssertThat(_canvas.AirCount).IsEqual(ChunkData.ChunkBlockCount);
        _canvas.ForcePut(Inside, BlockRegistry.NodeFillerId);
        _canvas.Dig(Inside);
        AssertThat(_canvas.GetBlock(Inside)).IsEqual(BlockRegistry.NodeFillerId);
    }

    [TestCase]
    public void ReplaceWritesBlocksOrAirButKeepsResourceNodes()
    {
        _canvas.Replace(Inside, BlockRegistry.StoneId);
        AssertThat(_canvas.GetBlock(Inside)).IsEqual(BlockRegistry.StoneId);
        _canvas.Replace(Inside, BlockRegistry.AirId);
        AssertThat(_canvas.GetBlock(Inside)).IsEqual(BlockRegistry.AirId);
        AssertThat(_canvas.AirCount).IsEqual(ChunkData.ChunkBlockCount);
        _canvas.ForcePut(Inside, BlockRegistry.NodeFillerId);
        _canvas.Replace(Inside, BlockRegistry.StoneId);
        AssertThat(_canvas.GetBlock(Inside)).IsEqual(BlockRegistry.NodeFillerId);
    }
}
