using System.Collections.Generic;
using System;
using Godot;

namespace VoxelTown;

/// <summary>
/// Our own queue in front of the WorkerThreadPool: jobs handed to the pool can't be cancelled
/// or reordered, so only a few are in flight and the rest wait here, where we can drop them.
/// </summary>
public class ChunkQueue
{
    public const double StatsWindowSeconds = 1.0;

    /// <summary>Emitted every StatsWindowSeconds. Rates are measured (jobs completed per second), not 1 / duration.</summary>
    public event Action<Dictionary<ChunkJobType, double>, Dictionary<ChunkJobType, double>> JobStats;

    /// <summary>About 2 per worker, so a worker never waits for the next frame's top-up. Keeps 2 cores for main + render.</summary>
    public int MaxJobsInFlight { get; set; } = Mathf.Max(2, (OS.GetProcessorCount() - 2) * 2);
    /// <summary>Off: jobs run on the main thread, in GetCompleted(). Same code, no threads: if a bug goes away, it's a race.</summary>
    public bool UseThreads { get; set; } = true;
    /// <summary>Without threads: main-thread time spent running jobs per frame.</summary>
    public int MainThreadBudgetUsec { get; set; } = 8000;
    public int ArtificialDelayMs { get; set; }

    /// <summary>
    /// Waiting jobs, nearest first. May contain jobs already started or cancelled: they're skipped
    /// when popped, which is cheaper than removing them from a long array.
    /// </summary>
    public List<ChunkJob> PendingJobs { get; set; } = [];
    /// <summary>Edits, without threads (with threads they start immediately).</summary>
    private readonly List<ChunkJob> _highPriorityPending = [];
    public List<ChunkJob> RunningJobs { get; set; } = [];
    private double _statsWindowLeftSeconds = StatsWindowSeconds;
    private readonly List<ChunkJob> _completedInWindow = [];

    public void GenerateAndMeshChunk(ChunkEntry chunk, TerrainGenerator terrainGenerator, Dictionary<Vector3I, Dictionary<int, int>> editsAround)
    {
        chunk.State = ChunkState.Generating;
        QueueJob(chunk, new ChunkJob.GenerateAndMesh(terrainGenerator, editsAround));
    }

    /// <summary>
    /// Re-mesh after an edit: high priority, starts immediately. The chunk stays READY, so the old
    /// mesh and collision stay until the new ones arrive. The ChunkData snapshot and its version
    /// are captured now, on the main thread.
    /// </summary>
    public void RemeshChunk(ChunkEntry chunk)
    {
        QueueJob(chunk, new ChunkJob.MeshNode(chunk.Data, chunk.Version), true);
    }

    public int GetPendingCount() => PendingJobs.Count + _highPriorityPending.Count;

    public int GetRunningCount() => RunningJobs.Count;

    /// <summary>
    /// Replaces the waiting jobs with orderedJobs (nearest first, from the World's scan of the
    /// loaded area). Jobs left out (chunks unloaded, or now outside the preload circle) are dropped;
    /// an entry still in range keeps its QueuedJob, so the next scan queues it again.
    /// Without this, chunks queued on a border crossing wait behind every older, farther job.
    /// </summary>
    public void ReplacePending(List<ChunkJob> orderedJobs)
    {
        PendingJobs = orderedJobs;
    }

    /// <summary>Call before freeing the World: running tasks still use the jobs' objects.</summary>
    public void WaitForAll()
    {
        foreach (ChunkJob job in RunningJobs)
        {
            WorkerThreadPool.WaitForTaskCompletion(job.TaskId);
            job.Discard();
        }
        RunningJobs.Clear();
        PendingJobs.Clear();
        _highPriorityPending.Clear();
    }

    private ChunkJob PopNextJob()
    {
        while (_highPriorityPending.Count > 0)
        {
            ChunkJob job = _highPriorityPending.PopFront();
            if (!job.IsCancelled())
                return job;
        }
        while (PendingJobs.Count > 0)
        {
            ChunkJob job = PendingJobs.PopFront();
            if (!job.IsStarted && !job.IsCancelled())
                return job;
        }
        return null;
    }

    private void MarkStarted(ChunkJob job)
    {
        job.IsStarted = true;
        if (job.Chunk.QueuedJob == job)
        {
            job.Chunk.QueuedJob = null;
        }
    }

    private void QueueJob(ChunkEntry chunk, ChunkJob job, bool highPriority = false)
    {
        job.Chunk = chunk;
        job.ChunkPosition = chunk.Position;
        job.IsHighPriority = highPriority;
        job.ArtificialDelayMs = ArtificialDelayMs;

        if (highPriority)
        {
            // Edits must feel instant: don't wait for a free slot.
            if (UseThreads)
            {
                StartJob(job);
            }
            else
            {
                _highPriorityPending.Add(job);
            }
        }
        else
        {
            chunk.QueuedJob = job;
            PendingJobs.Add(job);
        }
    }

    private void StartJob(ChunkJob job)
    {
        MarkStarted(job);
        job.TaskId = (int)WorkerThreadPool.AddTask(Callable.From(job.MeasureRun), job.IsHighPriority, "Chunk job");
        RunningJobs.Add(job);
    }

    private void StartJobs()
    {
        while (RunningJobs.Count < MaxJobsInFlight)
        {
            ChunkJob job = PopNextJob();
            if (job == null)
                return;
            StartJob(job);
        }
    }

    public List<ChunkJob> GetCompleted(double delta)
    {
        UpdateStats(delta);
        List<ChunkJob> completed = [];

        if (UseThreads)
        {
            // Rebuilt instead of erase() while iterating, which skips the element after each removal.
            List<ChunkJob> stillRunning = [];
            foreach (ChunkJob job in RunningJobs)
            {
                if (WorkerThreadPool.IsTaskCompleted(job.TaskId))
                {
                    // Instant here, but required once per task, and it's what makes the worker's writes visible.
                    WorkerThreadPool.WaitForTaskCompletion(job.TaskId);
                    completed.Add(job);
                }
                else
                {
                    stillRunning.Add(job);
                }
            }
            RunningJobs = stillRunning;
            StartJobs();
        }
        else
        {
            long startUsec = (long)Time.GetTicksUsec();
            while ((long)Time.GetTicksUsec() - startUsec < MainThreadBudgetUsec)
            {
                ChunkJob job = PopNextJob();
                if (job == null)
                    break;
                MarkStarted(job);
                job.MeasureRun();
                completed.Add(job);
            }
        }

        _completedInWindow.AddRange(completed);
        return completed;
    }

    private void UpdateStats(double delta)
    {
        _statsWindowLeftSeconds -= delta;
        if (_statsWindowLeftSeconds > 0.0)
            return;
        double elapsedSeconds = StatsWindowSeconds - _statsWindowLeftSeconds;
        _statsWindowLeftSeconds = StatsWindowSeconds;

        Dictionary<ChunkJobType, int> totalUsPerType = [];
        Dictionary<ChunkJobType, int> countPerType = [];
        foreach (ChunkJob job in _completedInWindow)
        {
            totalUsPerType[job.Type] = totalUsPerType.GetValueOrDefault(job.Type, 0) + job.DurationUs;
            countPerType[job.Type] = countPerType.GetValueOrDefault(job.Type, 0) + 1;
        }
        _completedInWindow.Clear();

        Dictionary<ChunkJobType, double> averageUsPerType = [];
        Dictionary<ChunkJobType, double> perSecondPerType = [];
        foreach (ChunkJobType type in countPerType.Keys)
        {
            averageUsPerType[type] = (double)totalUsPerType[type] / countPerType[type];
            perSecondPerType[type] = countPerType[type] / elapsedSeconds;
        }
        JobStats?.Invoke(averageUsPerType, perSecondPerType);
    }
}
