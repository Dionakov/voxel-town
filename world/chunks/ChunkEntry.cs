using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using Godot;

namespace VoxelTown;

public class ChunkEntry
{
    public Vector3I Position { get; }
    public ChunkState State { get; private set; } = ChunkState.Generating;
    /// <summary>
    /// Never modified in place: edits replace it with an edited copy, so a job holding the
    /// previous ChunkData keeps a consistent snapshot without a Mutex.
    /// </summary>
    public ChunkData? Data { get; private set; }
    public Chunk? Node { get; private set; }
    /// <summary>Incremented on every edit. Mesh jobs remember the version they were built from.</summary>
    public int Version { get; private set; }
    /// <summary>Version of the mesh currently shown, -1 before the first one.</summary>
    public int MeshedVersion { get; private set; } = -1;
    /// <summary>Set when the World forgets this entry: its pending jobs are skipped and its results dropped.</summary>
    public bool IsUnloaded { get; private set; }
    /// <summary>
    /// Its GenerateAndMesh job still waiting in the ChunkQueue (not started), if any. Lets the World
    /// move it to the front when the player comes closer.
    /// </summary>
    public ChunkJob? QueuedJob { get; set; }
    /// <summary>
    /// Set when an edit touched this chunk's padding while it was generating: its job's edit
    /// snapshot is older than the store. ChunkPresenter applies the store again when it arrives.
    /// </summary>
    public bool HasStaleEdits { get; set; }

    public ChunkEntry(Vector3I position)
    {
        Position = position;
    }

    public bool IsReady() => State == ChunkState.Ready;

    public bool IsGenerating() => State == ChunkState.Generating;

    /// <summary>The blocks can be read (and edited), whatever the state of the mesh.</summary>
    [MemberNotNullWhen(true, nameof(Data))]
    public bool HasData() => Data != null;

    /// <summary>newNode is null when there is nothing to draw.</summary>
    public void Loaded(ChunkData chunkData, Chunk? newNode)
    {
        Data = chunkData;
        Meshed(newNode, Version);
    }

    /// <summary>newNode is null when there is nothing to draw (the chunk became empty or enclosed).</summary>
    public void Meshed(Chunk? newNode, int meshVersion)
    {
        State = ChunkState.Ready;
        MeshedVersion = meshVersion;
        if (Node != null && Node != newNode)
        {
            Node.QueueFree();
        }
        Node = newNode;
        if (Node != null)
        {
            // World sits at the origin, so local position == global position.
            Node.Position = Position * ChunkData.ChunkSize;
        }
    }

    public void Unload()
    {
        IsUnloaded = true;
        if (Node != null)
        {
            Node.QueueFree();
            Node = null;
        }
    }

    public void SetBlock(Vector3I localPosition, BlockId blockId)
    {
        Debug.Assert(HasData(), "Only a loaded chunk can be edited");
        Data = Data.Duplicate();
        Data.SetBlock(localPosition, blockId);
        Version += 1;
    }

    public void ReplaceData(ChunkData newData)
    {
        Data = newData;
        Version += 1;
    }
}

public enum ChunkState
{
    // Initial state: its GenerateAndMesh job is waiting or running. No data yet.
    Generating,
    // Data, mesh and collision applied (or nothing to draw). Stays READY while an edit re-meshes it.
    Ready,
}
