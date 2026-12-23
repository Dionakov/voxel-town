using System.Collections.Generic;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public partial class ChunkMapTest
{
    public static readonly Vector3I Removed = new Vector3I(5, 5, 5);

    private ChunkMap _map = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _map = new ChunkMap();
        _map.Add(Vector3I.Zero).Loaded(ChunkData.FilledWith(BlockId.Stone), null);
    }

    [TestCase]
    public void RemovingABlockLeavesAir()
    {
        AssertThat(_map.RemoveBlock(Removed)).IsTrue();
        AssertThat(_map.GetBlock(Removed)).IsEqual(BlockId.Air);
    }

    [TestCase]
    public void WaterBesideOrAboveFillsARemovedBlock()
    {
        foreach (Vector3I direction in new Vector3I[] { Vector3I.Up, Vector3I.Left, Vector3I.Right, Vector3I.Forward, Vector3I.Back })
        {
            BeforeTest();
            _map.SetBlock(Removed + direction, BlockId.Water);
            _map.RemoveBlock(Removed);
            AssertThat(_map.GetBlock(Removed)).AppendFailureMessage($"water towards {direction}").IsEqual(BlockId.Water);
        }
    }

    [TestCase]
    public void WaterBelowDoesNotRiseIntoARemovedBlock()
    {
        _map.SetBlock(Removed + Vector3I.Down, BlockId.Water);
        _map.RemoveBlock(Removed);
        AssertThat(_map.GetBlock(Removed)).IsEqual(BlockId.Air);
    }

    [TestCase]
    public void RemovingABlockThatIsNotLoadedFails()
    {
        AssertThat(_map.RemoveBlock(new Vector3I(100, 5, 5))).IsFalse();
    }

    [TestCase]
    public void ItTellsWhichBlockChanged()
    {
        List<Vector3I> changed = [];
        _map.BlockChanged += changed.Add;
        _map.SetBlock(Removed, BlockId.Dirt);
        _map.SetBlock(Removed, BlockId.Dirt);
        AssertThat(changed).ContainsExactly(Removed);
    }

    [TestCase]
    public void ABlockIsLoadedOnceItsChunkHasData()
    {
        Vector3I nextChunk = new(1, 0, 0);
        _map.Add(nextChunk);
        AssertThat(_map.IsLoaded(Removed)).IsTrue();
        AssertThat(_map.IsLoaded(WorldCoords.ChunkToBlock(nextChunk))).AppendFailureMessage("still generating").IsFalse();
        AssertThat(_map.IsLoaded(new Vector3I(100, 5, 5))).AppendFailureMessage("no chunk").IsFalse();
    }
}
