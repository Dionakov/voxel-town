using System.Collections.Generic;
using Godot;

namespace VoxelTown;

public abstract class ChunkJob
{
    /// <summary>
    /// Rules: the worker only reads the job's inputs (set before it starts, never changed after)
    /// and only writes the job's outputs. The main thread reads the outputs only after
    /// wait_for_task_completion(), so no Mutex is needed.
    /// </summary>
    public ChunkJobType Type { get; set; }
    public int TaskId { get; set; } = -1;
    public bool IsStarted { get; set; }
    /// <summary>Only position is read on the worker (it never changes). Everything else stays on the main thread.</summary>
    public ChunkEntry Chunk { get; set; }
    public Vector3I ChunkPosition { get; set; }
    public bool IsHighPriority { get; set; }
    /// <summary>Debug: sleep at the end of Run(), to make races easy to reproduce (see World.ArtificialJobDelayMs).</summary>
    public int ArtificialDelayMs { get; set; }
    public int DurationUs { get; set; }

    // Outputs. Plain data only: the main thread turns them into a mesh, a shape and a node.
    public ChunkData ResultData { get; set; }
    public ChunkSurfaces ResultSurfaces { get; set; } = new();
    /// <summary>ChunkEntry.version the result was built from.</summary>
    public int DataVersion { get; set; }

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
    public void Discard()
    {
        ResultSurfaces = null;
        ResultData = null;
    }

    public class MeshNode : ChunkJob
    {
        /// <summary>Snapshot taken on the main thread when the job is queued.</summary>
        private readonly ChunkData _data;

        public MeshNode(ChunkData chunkData, int version)
        {
            Type = ChunkJobType.Mesh;
            _data = chunkData;
            DataVersion = version;
        }

        public override void Run()
        {
            // The edit may have made the chunk empty or enclosed: no surfaces = remove the old node.
            if (_data.NeedsMesh())
            {
                ResultSurfaces = ChunkMesher.Build(_data, ChunkPosition);
            }
        }
    }

    /// <summary>
    /// Loads a chunk: generates and meshes in one go. Possible because the generator also fills the
    /// padding, so no neighbor has to be loaded first. Chunks with nothing to draw are only generated.
    /// </summary>
    public class GenerateAndMesh : ChunkJob
    {
        public TerrainGenerator TerrainGenerator { get; set; }
        /// <summary>Snapshot from ChunkMap.GetEditsAround(), taken on the main thread when queued.</summary>
        public Dictionary<Vector3I, Dictionary<int, int>> EditsAround { get; set; } = [];

        public GenerateAndMesh(TerrainGenerator terrainGenerator, Dictionary<Vector3I, Dictionary<int, int>> editsAround)
        {
            Type = ChunkJobType.GenerateAndMesh;
            TerrainGenerator = terrainGenerator;
            EditsAround = editsAround;
        }

        public override void Run()
        {
            ResultData = TerrainGenerator.Generate(ChunkPosition);
            if (EditsAround.Count > 0)
            {
                // generate() may return the shared EmptyChunk / StoneChunk: edit our own copy.
                ResultData = ResultData.Duplicate();
                ChunkMap.ApplyEdits(ResultData, EditsAround);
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
