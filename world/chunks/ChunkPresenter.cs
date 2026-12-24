using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>The only place that creates chunk nodes: they're its children. Main thread only.</summary>
[GlobalClass]
public partial class ChunkPresenter : Node3D
{
    private static readonly PackedScene ChunkScene = GD.Load<PackedScene>("res://world/chunks/chunk.scn");

    private readonly ChunkMap _map;
    private List<ChunkJob> _waiting = [];

    public ChunkPresenter(ChunkMap map)
    {
        _map = map;
        Name = "Chunks";
    }

    public override void _ExitTree()
    {
        foreach (ChunkJob job in _waiting)
        {
            job.Discard();
        }
        _waiting.Clear();
    }

    public int GetWaitingCount() => _waiting.Count;

    public void AddResults(IReadOnlyList<ChunkJob> jobs)
    {
        _waiting.AddRange(jobs);
    }

    /// <summary>Applies finished jobs until the time is used up. At least one is applied per frame.</summary>
    public void Apply(int budgetUsec)
    {
        if (_waiting.Count == 0)
            return;
        long startUsec = (long)Time.GetTicksUsec();
        int appliedCount = 0;
        while (appliedCount < _waiting.Count)
        {
            ApplyResult(_waiting[appliedCount]);
            appliedCount += 1;
            if ((long)Time.GetTicksUsec() - startUsec >= budgetUsec)
                break;
        }
        _waiting = _waiting[appliedCount..];
    }

    private void ApplyResult(ChunkJob job)
    {
        if (!_map.IsCurrent(job.Chunk))
        {
            job.Discard();
            return;
        }
        switch (job)
        {
            case ChunkJob.GenerateAndMesh generated:
                OnChunkLoaded(generated);
                break;
            case ChunkJob.Mesh remeshed:
                OnChunkRemeshed(remeshed);
                break;
        }
    }

    /// <summary>
    /// First load. The job applied the stored edits it was given. If an edit touched this chunk's
    /// padding since (it was generating, SetBlock() marked it), apply the store again and re-mesh:
    /// the mesh shown until then is the job's.
    /// </summary>
    private void OnChunkLoaded(ChunkJob.GenerateAndMesh job)
    {
        ChunkEntry entry = job.Chunk;
        Chunk? chunkNode = BuildNode(entry, job.ResultSurfaces, job.ResultData);
        entry.Loaded(job.ResultData, chunkNode);
        if (chunkNode != null)
        {
            AddBoulders(chunkNode, entry.Position, job.ResultData);
        }
        if (entry.HasStaleEdits)
        {
            _map.ApplyLateEdits(entry);
        }
    }

    /// <summary>Every edit queues its own job, so only the newest result matters.</summary>
    private void OnChunkRemeshed(ChunkJob.Mesh job)
    {
        ChunkEntry entry = job.Chunk;
        if (job.DataVersion <= entry.MeshedVersion)
        {
            // An older mesh arriving after a newer one: showing it would bring back an edited block.
            job.Discard();
            return;
        }
        entry.Meshed(BuildNode(entry, job.ResultSurfaces, job.Data), job.DataVersion);
    }

    /// <summary>
    /// Returns the node showing these surfaces, or null when there is nothing to draw. A chunk with
    /// node anchors always gets one: its boulders live under it. An edit reuses the node that's
    /// already shown: no free + instantiate, no flicker, and the boulders stay.
    /// </summary>
    private Chunk? BuildNode(ChunkEntry entry, ChunkSurfaces surfaces, ChunkData data)
    {
        if (surfaces.IsEmpty() && data.NodeAnchors.Count == 0)
            return null;
        Chunk? chunkNode = entry.Node;
        if (chunkNode == null)
        {
            chunkNode = ChunkScene.Instantiate<Chunk>();
            AddChild(chunkNode);
        }
        chunkNode.ApplySurfaces(surfaces);
        return chunkNode;
    }

    public Boulder? FindBoulder(Vector3I anchor)
    {
        ChunkEntry? entry = _map.GetEntry(WorldCoords.BlockToChunk(anchor));
        if (entry == null || entry.Node == null)
            return null;
        foreach (Node child in entry.Node.GetChildren())
        {
            if (child is Boulder boulder && boulder.Anchor == anchor)
                return boulder;
        }
        return null;
    }

    /// <summary>One boulder per anchor, under the chunk node: freed with it when the chunk unloads.</summary>
    private static void AddBoulders(Chunk chunkNode, Vector3I chunkPosition, ChunkData data)
    {
        Vector3I chunkOrigin = chunkPosition * ChunkData.ChunkSize;
        foreach (Vector3I localAnchor in data.NodeAnchors)
        {
            BlockType block = BlockRegistry.GetType(data.GetBlock(localAnchor));
            chunkNode.AddChild(new Boulder(chunkOrigin + localAnchor, localAnchor, block));
        }
    }
}
