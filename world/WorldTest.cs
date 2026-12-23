using System.Collections.Generic;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public partial class WorldTest
{
    public static IEnumerable<object[]> WorldToBlockCases =>
    [
        [new Vector3(2.25f, 1.5f, 0.5f), new Vector3I(2, 1, 0)], // positive values
        [new Vector3(-2.25f, 1.5f, 0.5f), new Vector3I(-3, 1, 0)], // negative values
        [new Vector3(-2, 1, 0), new Vector3I(-2, 1, 0)], // whole values
        [new Vector3(-0.3f, 4.9f, 0.0f), new Vector3I(-1, 4, 0)], // 2.2 table: just below zero
    ];

    [TestCase]
    [DataPoint(nameof(WorldToBlockCases))]
    public void WorldToBlock(Vector3 worldPosition, Vector3I expected)
    {
        AssertThat(WorldCoords.WorldToBlock(worldPosition)).IsEqual(expected);
    }

    public static IEnumerable<object[]> BlockToChunkAndLocalCases =>
    [
        [new Vector3I(0, 0, 0), new Vector3I(0, 0, 0), new Vector3I(0, 0, 0)], // origin
        [new Vector3I(15, 15, 15), new Vector3I(0, 0, 0), new Vector3I(15, 15, 15)], // last block of chunk 0
        [new Vector3I(16, 0, 0), new Vector3I(1, 0, 0), new Vector3I(0, 0, 0)], // first block of chunk 1
        [new Vector3I(-1, 4, 0), new Vector3I(-1, 0, 0), new Vector3I(15, 4, 0)], // just below zero
        [new Vector3I(-16, 0, 0), new Vector3I(-1, 0, 0), new Vector3I(0, 0, 0)], // first block of chunk -1
        [new Vector3I(-17, -1, 33), new Vector3I(-2, -1, 2), new Vector3I(15, 15, 1)], // last block of chunk -2
    ];

    [TestCase]
    [DataPoint(nameof(BlockToChunkAndLocalCases))]
    public void BlockToChunkAndLocal(Vector3I block, Vector3I chunk, Vector3I local)
    {
        AssertThat(WorldCoords.BlockToChunk(block)).AppendFailureMessage("chunk").IsEqual(chunk);
        AssertThat(WorldCoords.BlockToLocal(block)).AppendFailureMessage("local").IsEqual(local);
        AssertThat(WorldCoords.ChunkToBlock(chunk) + local).AppendFailureMessage("round trip").IsEqual(block);
    }
}
