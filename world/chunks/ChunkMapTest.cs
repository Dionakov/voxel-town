using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public partial class ChunkMapTest
{
    public static readonly Vector3I Removed = new Vector3I(5, 5, 5);

    private ChunkMap _map;

    [BeforeTest]
    public void BeforeTest()
    {
        _map = new ChunkMap();
        _map.Add(Vector3I.Zero).Loaded(ChunkData.FilledWith(BlockRegistry.StoneId), null);
    }

    [TestCase]
    public void RemovingABlockLeavesAir()
    {
        AssertThat(_map.RemoveBlock(Removed)).IsTrue();
        AssertThat(_map.GetBlock(Removed)).IsEqual(BlockRegistry.AirId);
    }

    [TestCase]
    public void WaterBesideOrAboveFillsARemovedBlock()
    {
        foreach (Vector3I direction in new Vector3I[] { Vector3I.Up, Vector3I.Left, Vector3I.Right, Vector3I.Forward, Vector3I.Back })
        {
            BeforeTest();
            _map.SetBlock(Removed + direction, BlockRegistry.WaterId);
            _map.RemoveBlock(Removed);
            AssertThat(_map.GetBlock(Removed)).AppendFailureMessage($"water towards {direction}").IsEqual(BlockRegistry.WaterId);
        }
    }

    [TestCase]
    public void WaterBelowDoesNotRiseIntoARemovedBlock()
    {
        _map.SetBlock(Removed + Vector3I.Down, BlockRegistry.WaterId);
        _map.RemoveBlock(Removed);
        AssertThat(_map.GetBlock(Removed)).IsEqual(BlockRegistry.AirId);
    }

    [TestCase]
    public void RemovingABlockThatIsNotLoadedFails()
    {
        AssertThat(_map.RemoveBlock(new Vector3I(100, 5, 5))).IsFalse();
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
