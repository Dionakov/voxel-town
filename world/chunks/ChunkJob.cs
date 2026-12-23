using System.Collections.Generic;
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
    public Vector3I ChunkPosition { get; } = chunk.Position;
    public bool IsHighPriority { get; init; }
    /// <summary>Debug: sleep at the end of Run(), to make races easy to reproduce (see World.ArtificialJobDelayMs).</summary>
    public int ArtificialDelayMs { get; init; }
    public int DurationUs { get; private set; }

    // Outputs. Plain data only: the main thread turns them into a mesh, a shape and a node.
    public ChunkSurfaces ResultSurfaces { get; private set; } = new();

    public abstract void Run();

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

    /// <summary>For a result that will never be applied. Results are plain data, so there's nothing to free.</summary>
    public virtual void Discard()
    {
        ResultSurfaces = new ChunkSurfaces();
    }

    /// <summary>Meshes the chunk's blocks as they are now, on the main thread, when the job is created.</summary>
    public class Mesh(ChunkEntry chunk, ChunkData data) : ChunkJob(chunk, ChunkJobType.Mesh)
    {
        public ChunkData Data { get; } = data;

        /// <summary>The ChunkEntry.Version of those blocks.</summary>
        public int DataVersion { get; } = chunk.Version;

        public override void Run()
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
    /// <param name="editsAround">Snapshot from ChunkMap.GetEditsAround(), taken on the main thread.</param>
    public class GenerateAndMesh(ChunkEntry chunk, TerrainGenerator generator, Dictionary<Vector3I, Dictionary<int, BlockId>> editsAround)
        : ChunkJob(chunk, ChunkJobType.GenerateAndMesh)
    {
        /// <summary>Empty until the job has run.</summary>
        public ChunkData ResultData { get; private set; } = TerrainGenerator.EmptyChunk;

        public override void Discard()
        {
            base.Discard();
            ResultData = TerrainGenerator.EmptyChunk;
        }

        public override void Run()
        {
            ResultData = generator.Generate(ChunkPosition);
            if (editsAround.Count > 0)
            {
                // generate() may return the shared EmptyChunk / StoneChunk: edit our own copy.
                ResultData = ResultData.Duplicate();
                ChunkMap.ApplyEdits(ResultData, editsAround);
            }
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
