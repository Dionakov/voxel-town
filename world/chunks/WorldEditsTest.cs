using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class WorldEditsTest
{
    private static readonly Vector3I Chunk = new(2, 3, -4);
    private static readonly Vector3I Corner = new(15, 7, 0);

    private readonly ChunkData _stone = ChunkData.FilledWith(BlockId.Stone);

    [TestCase]
    public void AddingAnEditLeavesTheOldEditsAlone()
    {
        WorldEdits before = WorldEdits.None.With(Chunk, Corner, BlockId.Dirt);
        WorldEdits after = before.With(Chunk, Corner, BlockId.Log);
        AssertThat(before.Chunks[Chunk].Blocks[Corner]).IsEqual(BlockId.Dirt);
        AssertThat(after.Chunks[Chunk].Blocks[Corner]).IsEqual(BlockId.Log);
        AssertThat(WorldEdits.None.Chunks.Count).IsZero();
    }

    [TestCase]
    public void AnEditedChunkIsACopy()
    {
        ChunkData edited = WorldEdits.None.With(Chunk, Corner, BlockId.Dirt).ApplyTo(_stone, Chunk);
        AssertThat(edited.GetBlock(Corner)).IsEqual(BlockId.Dirt);
        AssertThat(_stone.GetBlock(Corner)).IsEqual(BlockId.Stone);
    }

    [TestCase]
    public void AChunkWithNoEditsAroundIsNotCopied()
    {
        WorldEdits farAway = WorldEdits.None.With(Chunk + new Vector3I(2, 0, 0), Corner, BlockId.Dirt);
        AssertThat(farAway.ApplyTo(_stone, Chunk)).IsSame(_stone);
    }

    [TestCase]
    public void AnEditOnTheEdgeAlsoGoesInThePaddingOfItsNeighbors()
    {
        WorldEdits edits = WorldEdits.None.With(Chunk, Corner, BlockId.Dirt);
        foreach (Vector3I offset in new Vector3I[] { new(1, 0, 0), new(0, 0, -1), new(1, 0, -1) })
        {
            ChunkData neighbor = edits.ApplyTo(_stone, Chunk + offset);
            AssertThat(neighbor.GetBlock(Corner - offset * ChunkData.ChunkSize)).AppendFailureMessage($"neighbor {offset}").IsEqual(BlockId.Dirt);
        }
    }
}
