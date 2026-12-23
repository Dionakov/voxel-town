using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace VoxelTown;

/// <summary>
/// Race test: runs main.tscn with a 300 ms delay on every chunk job, so edits and
/// unloads land while jobs are running. Also: edits survive unloading, and border edits next
/// to a generating chunk reach its padding. Run this scene (F6) and read the output.
/// </summary>
public partial class WorldRaceTest : Node
{
    public static readonly PackedScene MainScene = GD.Load<PackedScene>("res://main.tscn");
    public const int JobDelayMs = 300;

    private World _world = null!;
    private Player _player = null!;
    private int _failures;

    public override void _Ready()
    {
        Main main = MainScene.Instantiate<Main>();
        _world = (World)main.GetNode("World");
        _player = (Player)main.GetNode("Player");
        // Exports must be set before World._ready(), which reads them.
        _world.ArtificialJobDelayMs = JobDelayMs;
        // Never touch the player's save. get_tree().quit() doesn't save.
        main.WorldName = "race_test";
        main.StartFresh = true;
        AddChild(main);
        Callable.From(() => { _ = Run(); }).CallDeferred();
    }

    private async Task Run()
    {
        while (_world.IsLoading)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        GD.Print($"--- World race test (job delay {JobDelayMs} ms) ---");

        await TestEditDuringJob();
        await WaitForNeighborsOfPlayerChunk();
        TestCornerEditUpdatesNeighbors();
        await TestLeaveAndComeBack();
        await TestEditsSurviveUnload();
        await TestBorderEditNextToGeneratingChunk();

        GD.Print($"--- {(_failures == 0 ? "ALL PASSED" : $"{_failures} FAILED")} ---");
        // Quit while hundreds of jobs are still queued/running: _ExitTree must wait for them cleanly.
        World.QueueStats queueStats = _world.GetQueueStats();
        GD.Print($"Quitting with {queueStats.Pending} jobs pending and {queueStats.Running} running...");
        GetTree().Quit();
    }

    private async Task TestEditDuringJob()
    {
        Vector3I blockPosition = WorldCoords.WorldToBlock(_player.GlobalPosition) + Vector3I.Down;
        ChunkEntry chunk = _world.GetChunkEntry(WorldCoords.BlockToChunk(blockPosition))!;
        _world.SetBlock(blockPosition, BlockRegistry.AirId);
        Check("data changes immediately", _world.GetBlock(blockPosition) == BlockRegistry.AirId);
        Check("chunk stays READY while re-meshing (still solid for raycast/physics)", chunk.IsReady());

        // Second edit while the first re-mesh job is still sleeping.
        await ToSignal(GetTree().CreateTimer(0.1), SceneTreeTimer.SignalName.Timeout);
        Vector3I secondPosition = blockPosition + Vector3I.Down;
        _world.SetBlock(secondPosition, BlockRegistry.AirId);

        await ToSignal(GetTree().CreateTimer(JobDelayMs * 3 / 1000.0), SceneTreeTimer.SignalName.Timeout);
        Check("both edits kept in the data", _world.GetBlock(blockPosition) == BlockRegistry.AirId && _world.GetBlock(secondPosition) == BlockRegistry.AirId);
        Check($"shown mesh is the latest version (v{chunk.MeshedVersion} == v{chunk.Version})", chunk.MeshedVersion == chunk.Version);
    }

    private async Task WaitForNeighborsOfPlayerChunk()
    {
        Vector3I chunkPosition = WorldCoords.WorldToChunk(_player.GlobalPosition);
        foreach (Vector3I offset in new Vector3I[] { new Vector3I(-1, 0, 0), new Vector3I(0, 0, -1), new Vector3I(-1, 0, -1) })
        {
            while (_world.GetChunkEntry(chunkPosition + offset)?.Data == null)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
        }
    }

    private void TestCornerEditUpdatesNeighbors()
    {
        Vector3I chunkPosition = WorldCoords.WorldToChunk(_player.GlobalPosition);
        // Local (0, 5, 0): touches the -X, -Z and -X-Z neighbors.
        Vector3I blockPosition = chunkPosition * ChunkData.ChunkSize + new Vector3I(0, 5, 0);
        _world.SetBlock(blockPosition, BlockRegistry.DirtId);
        foreach (Vector3I offset in new Vector3I[] { new Vector3I(-1, 0, 0), new Vector3I(0, 0, -1), new Vector3I(-1, 0, -1) })
        {
            ChunkEntry? neighbor = _world.GetChunkEntry(chunkPosition + offset);
            if (neighbor == null || !neighbor.HasData())
                continue;
            Vector3I paddingPosition = new Vector3I(0, 5, 0) - offset * ChunkData.ChunkSize;
            Check($"neighbor {offset} padding {paddingPosition} updated", neighbor.Data.GetBlock(paddingPosition) == BlockRegistry.DirtId);
        }
    }

    private async Task TestLeaveAndComeBack()
    {
        Vector3I here = WorldCoords.WorldToChunk(_player.GlobalPosition);
        Vector3I farAway = here + new Vector3I(100, 0, 0);
        // Unload everything around us (jobs in flight), then come back right away: new entries,
        // while the old jobs are still running. Their results must be dropped.
        _world.SetFocusChunk(farAway);
        _world.SetFocusChunk(here);
        // Long enough for the old jobs to finish (and be dropped) and new ones to be applied.
        await ToSignal(GetTree().CreateTimer(JobDelayMs * 8 / 1000.0), SceneTreeTimer.SignalName.Timeout);

        Dictionary<Vector3I, int> nodesPerPosition = [];
        foreach (Node child in _world.GetNode("Chunks").GetChildren())
        {
            if (child is Chunk chunk && !child.IsQueuedForDeletion())
            {
                Vector3I position = WorldCoords.WorldToChunk(chunk.Position);
                nodesPerPosition[position] = nodesPerPosition.GetValueOrDefault(position, 0) + 1;
            }
        }
        int duplicates = nodesPerPosition.Values.Where(count => count > 1).Count();
        Check($"no chunk drawn twice after leaving and coming back ({nodesPerPosition.Count} positions shown)", duplicates == 0);

        int staleNodes = 0;
        foreach (Vector3I chunkPosition in nodesPerPosition.Keys)
        {
            ChunkEntry? entry = _world.GetChunkEntry(chunkPosition);
            if (entry == null || entry.Node == null || entry.Node.Position != (Vector3)(chunkPosition * ChunkData.ChunkSize))
            {
                staleNodes += 1;
            }
        }
        Check("every shown node belongs to a current entry", staleNodes == 0);
    }

    /// <summary>An edit on a corner comes back after its chunks unload and reload, padding included.</summary>
    private async Task TestEditsSurviveUnload()
    {
        Vector3I here = WorldCoords.WorldToChunk(_player.GlobalPosition);
        await WaitForData(here, [Vector3I.Zero]);
        // Local (15, 6, 15): touches the +X, +Z and +X+Z neighbors.
        Vector3I localPosition = new Vector3I(15, 6, 15);
        Vector3I blockPosition = here * ChunkData.ChunkSize + localPosition;
        _world.SetBlock(blockPosition, BlockRegistry.DirtId);

        _world.SetFocusChunk(here + new Vector3I(100, 0, 0));
        Check("chunk unloaded", _world.GetChunkEntry(here) == null);
        _world.SetFocusChunk(here);
        List<Vector3I> offsets = [Vector3I.Zero, new Vector3I(1, 0, 0), new Vector3I(0, 0, 1), new Vector3I(1, 0, 1)];
        if (!await WaitForData(here, offsets))
        {
            Check("chunks reloaded in time", false);
            return;
        }
        Check("edit back after reload", _world.GetBlock(blockPosition) == BlockRegistry.DirtId);
        foreach (Vector3I offset in offsets[1..])
        {
            Vector3I paddingPosition = localPosition - offset * ChunkData.ChunkSize;
            Check($"reloaded neighbor {offset} padding {paddingPosition} has the edit", _world.GetChunkEntry(here + offset)?.Data?.GetBlock(paddingPosition) == BlockRegistry.DirtId);
        }
    }

    /// <summary>
    /// An edit on the border of a loaded chunk and a generating one. The generating one's
    /// job snapshot is older than the edit: its padding must still get it.
    /// </summary>
    private async Task TestBorderEditNextToGeneratingChunk()
    {
        // Move the player too: left behind in unloaded chunks, they'd fall and pull the focus back.
        Vector2I farColumn = new Vector2I(Rounding.RoundToInt(_player.GlobalPosition.X) + 200 * ChunkData.ChunkSize, Rounding.RoundToInt(_player.GlobalPosition.Z));
        Vector3I spawn = _world.GetSpawnPosition(farColumn);
        _player.Respawn(spawn);
        Vector3I farAway = WorldCoords.BlockToChunk(spawn);
        _world.SetFocusChunk(farAway);
        List<Vector3I> faceOffsets = [new Vector3I(1, 0, 0), new Vector3I(-1, 0, 0), new Vector3I(0, 0, 1), new Vector3I(0, 0, -1), new Vector3I(0, 1, 0), new Vector3I(0, -1, 0)];
        long deadlineMsec = (long)Time.GetTicksMsec() + 10000;
        while ((long)Time.GetTicksMsec() < deadlineMsec)
        {
            ChunkEntry? loaded = _world.GetChunkEntry(farAway);
            if (loaded != null && loaded.HasData())
            {
                foreach (Vector3I offset in faceOffsets)
                {
                    ChunkEntry? generating = _world.GetChunkEntry(farAway + offset);
                    if (generating == null || generating.HasData())
                        continue;
                    // The block of the loaded chunk on the face touching the generating one.
                    Vector3I localPosition = new Vector3I(8, 8, 8);
                    for (int axis = 0; axis < 3; axis++)
                    {
                        if (offset[axis] != 0)
                        {
                            localPosition[axis] = offset[axis] > 0 ? 15 : 0;
                        }
                    }
                    int blockId = loaded.Data.GetBlock(localPosition) != BlockRegistry.DirtId ? BlockRegistry.DirtId : BlockRegistry.StoneId;
                    _world.SetBlock(farAway * ChunkData.ChunkSize + localPosition, blockId);
                    Check("generating neighbor marked stale", generating.HasStaleEdits);
                    while (!generating.IsReady() || generating.MeshedVersion != generating.Version)
                    {
                        if (generating.IsUnloaded || (long)Time.GetTicksMsec() > deadlineMsec)
                        {
                            Check("generating neighbor loaded in time", false);
                            return;
                        }
                        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    }
                    Vector3I paddingPosition = localPosition - offset * ChunkData.ChunkSize;
                    Check($"late neighbor {offset} padding {paddingPosition} has the edit", generating.Data?.GetBlock(paddingPosition) == blockId);
                    Check("late neighbor no longer stale", !generating.HasStaleEdits);
                    return;
                }
            }
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        Check("found a loaded chunk next to a generating one", false);
    }

    /// <summary>Waits until every chunk at center + offset has data. False after a timeout.</summary>
    private async Task<bool> WaitForData(Vector3I center, List<Vector3I> offsets)
    {
        long deadlineMsec = (long)Time.GetTicksMsec() + 10000;
        foreach (Vector3I offset in offsets)
        {
            while (true)
            {
                ChunkEntry? entry = _world.GetChunkEntry(center + offset);
                if (entry != null && entry.HasData())
                    break;
                if ((long)Time.GetTicksMsec() > deadlineMsec)
                    return false;
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
        }
        return true;
    }

    private void Check(string testName, bool passed)
    {
        if (passed)
        {
            GD.Print($"SUCCESS [{testName}]");
        }
        else
        {
            _failures += 1;
            GD.PrintErr($"FAILURE [{testName}]");
        }
    }
}
