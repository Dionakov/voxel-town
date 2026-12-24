using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class ChunkStreamerTest
{
    private const int WorldHeight = 1;

    [TestCase]
    public void AShorterViewUnloadsWhatIsFar()
    {
        ChunkMap map = new();
        ChunkStreamer streamer = Start(map, radius: 6);
        AssertThat(map.GetEntry(new Vector3I(6, 0, 0))).IsNotNull();

        streamer.Resize(loadRadius: 3, unloadRadius: 3);
        streamer.ContinueScan(int.MaxValue);
        AssertThat(map.GetEntry(new Vector3I(4, 0, 0))).IsNull();
        AssertThat(map.GetEntry(new Vector3I(3, 0, 0))).IsNotNull();
    }

    [TestCase]
    public void ALongerViewLoadsMore()
    {
        ChunkMap map = new();
        ChunkStreamer streamer = Start(map, radius: 3);
        streamer.Resize(loadRadius: 6, unloadRadius: 6);
        streamer.ContinueScan(int.MaxValue);
        AssertThat(map.GetEntry(new Vector3I(0, 0, -6))).IsNotNull();
    }

    /// <summary>Nobody runs the jobs that wait in the queue, because these tests only look at the entries.</summary>
    private static ChunkStreamer Start(ChunkMap map, int radius)
    {
        ChunkStreamer streamer = new(map, new ChunkQueue(), new TerrainGenerator(1, TestContent.World), radius, radius, WorldHeight, lookWeight: 1.0);
        streamer.Start(Vector3I.Zero);
        streamer.ContinueScan(int.MaxValue);
        return streamer;
    }
}
