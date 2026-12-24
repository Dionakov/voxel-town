using Godot;

namespace VoxelTown;

/// <summary>
/// Work on one chunk, done by a worker thread. The worker only reads the job's inputs, which never change,
/// and only writes its outputs. The main thread reads the outputs only after WaitForTaskCompletion(), so
/// no lock is needed.
/// </summary>
public abstract class ChunkJob(ChunkEntry chunk, ChunkJobType type)
{
    public ChunkJobType Type { get; } = type;
    public int TaskId { get; set; } = -1;
    public bool IsStarted { get; set; }
    /// <summary>Only position is read on the worker (it never changes). Everything else stays on the main thread.</summary>
    public ChunkEntry Chunk { get; } = chunk;
    private Vector3I ChunkPosition { get; } = chunk.Position;
    public bool IsHighPriority { get; init; }
    /// <summary>Debug: sleep at the end of Run(), to make races easy to reproduce (see World.ArtificialJobDelayMs).</summary>
    public int ArtificialDelayMs { get; init; }
    public int DurationUs { get; private set; }

    // Outputs. Plain data only: the main thread turns them into a mesh, a shape and a node.
    public ChunkSurfaces ResultSurfaces { get; private set; } = new();

    protected abstract void Run();

    public void MeasureRun()
    {
        long startTime = (long)Time.GetTicksUsec();
        Run();
        if (ArtificialDelayMs > 0)
        {
            OS.DelayMsec(ArtificialDelayMs);
        }
        DurationUs = (int)((long)Time.GetTicksUsec() - startTime);
    }

    public bool IsCancelled() => Chunk.IsUnloaded;

    /// <summary>Call it for a result that will never be applied. Results are plain data, so there is nothing to free.</summary>
    public virtual void Discard()
    {
        ResultSurfaces = new ChunkSurfaces();
    }

    /// <summary>Meshes the chunk's blocks as they are now, on the main thread, when the job is created.</summary>
    public class Mesh(ChunkEntry chunk, ChunkData data) : ChunkJob(chunk, ChunkJobType.Mesh)
    {
        public ChunkData Data { get; } = data;

        /// <summary>The value of ChunkEntry.Version for those blocks.</summary>
        public int DataVersion { get; } = chunk.Version;

        protected override void Run()
        {
            // The edit may have made the chunk empty or enclosed: no surfaces = remove the old node.
            if (Data.NeedsMesh())
            {
                ResultSurfaces = ChunkMesher.Build(Data, ChunkPosition);
            }
        }
    }

    /// <summary>
    /// Loads a chunk: generates and meshes in one go. Possible because the generator also fills the
    /// padding, so no neighbor has to be loaded first. Chunks with nothing to draw are only generated.
    /// </summary>
    /// <param name="edits">The edits at the time when the job is created. Later ones are applied when the job is done, see ChunkEntry.HasStaleEdits.</param>
    public class GenerateAndMesh(ChunkEntry chunk, TerrainGenerator generator, WorldEdits edits)
        : ChunkJob(chunk, ChunkJobType.GenerateAndMesh)
    {
        /// <summary>Empty until the job has run.</summary>
        public ChunkData ResultData { get; private set; } = TerrainGenerator.EmptyChunk;

        public override void Discard()
        {
            base.Discard();
            ResultData = TerrainGenerator.EmptyChunk;
        }

        protected override void Run()
        {
            ResultData = edits.ApplyTo(generator.Generate(ChunkPosition), ChunkPosition);
            if (ResultData.NeedsMesh())
            {
                ResultSurfaces = ChunkMesher.Build(ResultData, ChunkPosition);
            }
        }
    }
}

public enum ChunkJobType
{
    GenerateAndMesh,
    Mesh,
}
