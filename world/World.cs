using System;
using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>
/// The work is delegated:
/// - ChunkMap: the chunk entries, and block access across chunks
/// - ChunkStreamer: which chunks should exist around the focus
/// - ChunkQueue: the jobs, run on worker threads
/// - ChunkPresenter (the "Chunks" child): finished jobs -> meshes, collision and nodes
/// World doesn't know the player: Main gives it a focus with Start(), SetFocusChunk() and
/// SetFocusDirection().
/// </summary>
[GlobalClass]
public partial class World : Node3D, IBlockSpace
{
    /// <summary>In chunks. High enough for the highest ground plus a tree on top.</summary>
    public const int WorldHeight = 9;
    /// <summary>Starts again at 0 each hour, because shaders lose precision with large numbers.</summary>
    private const double ShaderTimeRollover = 3600.0;
    private double _shaderSeconds;

    [Signal]
    public delegate void AreaLoadingEventHandler();
    /// <summary>Raised when the focus chunk and the one below it are ready.</summary>
    [Signal]
    public delegate void AreaReadyEventHandler(World world);
    /// <summary>Raised with the position of a block that was replaced by another one. Loading a chunk doesn't raise it.</summary>
    public event Action<Vector3I>? BlockChanged;
    public event Action<IReadOnlyDictionary<ChunkJobType, double>, IReadOnlyDictionary<ChunkJobType, double>>? JobStats;

    /// <summary>In chunks.</summary>
    [Export]
    public int LoadRadius { get; set; } = 8;
    /// <summary>
    /// Chunks are unloaded this many chunks beyond LoadRadius (hysteresis: stepping back and forth
    /// across a border doesn't unload and reload a row each time).
    /// </summary>
    [Export]
    public int UnloadRadiusDelta { get; set; } = 2;
    /// <summary>
    /// How much the look direction reorders loading: a chunk straight behind loads with chunks
    /// (1 + this) times farther ahead. 0 = nearest first.
    /// </summary>
    [Export(PropertyHint.Range, "0.0,3.0,0.1")]
    public double LookDirectionWeight { get; set; } = 1.0;

    [ExportGroup("Debug")]
    [Export]
    public bool UseThreads { get; set; } = true; // Off: chunk jobs run on the main thread. Use it to tell a race from an ordinary logic bug.
    /// <summary>Added at the end of every chunk job, to make races likely (try 300). Keep it at 0 to play.</summary>
    [Export]
    public int ArtificialJobDelayMs { get; set; }
    /// <summary>
    /// Main-thread time per frame for applying finished jobs (add_child, first use of collision).
    /// At least one result is applied per frame.
    /// </summary>
    [Export]
    public int ApplyBudgetUsec { get; set; } = 2000;
    [Export]
    public int ScanBudgetUsec { get; set; } = 1500;

    public bool IsLoading
    {
        get;
        set
        {
            if (value == field)
                return;

            field = value;
            if (value)
            {
                EmitSignal(SignalName.AreaLoading);
            }
            else
            {
                EmitSignal(SignalName.AreaReady, this);
            }
        }
    }

    public TerrainGenerator TerrainGenerator { get; private set; } = null!; // Set by Start().
    private readonly ChunkMap _map = new();
    private readonly ChunkQueue _queue = new();
    private ChunkStreamer _streamer = null!; // Set by Start().
    private ChunkPresenter _presenter = null!;
    /// <summary>The streamer only follows the column of this chunk, not its height.</summary>
    private Vector3I _focusChunk;

    public World()
    {
        _queue.JobStats += (averageDurationUsPerType, completedPerSecondPerType) =>
            JobStats?.Invoke(averageDurationUsPerType, completedPerSecondPerType);
        _map.BlockChanged += position => BlockChanged?.Invoke(position);
    }

    public override void _Ready()
    {
        // Exported values are assigned after the constructor(), so anything that reads them goes here.
        _queue.UseThreads = UseThreads;
        _queue.ArtificialDelayMs = ArtificialJobDelayMs;
        _presenter = new ChunkPresenter(_map);
        AddChild(_presenter);
        Performance.AddCustomMonitor("Loaded chunks", Callable.From(() => CountChunks().WithNode));
        Performance.AddCustomMonitor("Jobs in flight", Callable.From(_queue.GetRunningCount));
        Performance.AddCustomMonitor("Pending jobs", Callable.From(_queue.GetPendingCount));
    }

    public override void _ExitTree()
    {
        // Running tasks still use our jobs and the generator: wait for them before we're freed.
        _queue.WaitForAll();
        // The next world adds its own.
        Performance.RemoveCustomMonitor("Loaded chunks");
        Performance.RemoveCustomMonitor("Jobs in flight");
        Performance.RemoveCustomMonitor("Pending jobs");
    }

    public WorldEdits Edits => _map.Edits;

    /// <summary>
    /// Call it once, before the first frame. It loads the chunks around focusBlockPosition, starting with those
    /// towards lookDirection. The loading screen hides the game meanwhile, so the first scan runs at once instead of
    /// being spread over several frames.
    /// </summary>
    public void Start(TerrainGenerator generator, WorldEdits edits, Vector3I focusBlockPosition, Vector3 lookDirection)
    {
        TerrainGenerator = generator;
        _map.Edits = edits;
        _streamer = new ChunkStreamer(_map, _queue, generator, LoadRadius, LoadRadius + UnloadRadiusDelta, WorldHeight, LookDirectionWeight);
        _streamer.SetLookDirection(lookDirection);
        _focusChunk = WorldCoords.BlockToChunk(focusBlockPosition);
        IsLoading = true;
        _streamer.Start(_focusChunk);
        _streamer.ContinueScan(int.MaxValue);
    }

    /// <summary>Changes LoadRadius while the game runs.</summary>
    public void ChangeLoadRadius(int loadRadius)
    {
        if (loadRadius == LoadRadius)
            return;
        LoadRadius = loadRadius;
        _streamer.Resize(LoadRadius, LoadRadius + UnloadRadiusDelta);
    }

    public void SetFocusChunk(Vector3I chunkPosition)
    {
        _focusChunk = chunkPosition;
        Vector3I center = _streamer.GetCenter();
        if (center.X != chunkPosition.X || center.Z != chunkPosition.Z)
        {
            _streamer.MoveTo(chunkPosition);
        }
        if (!IsAreaReady())
        {
            IsLoading = true;
        }
    }

    /// <summary>Makes the chunks in that direction load first. Cheap to call every frame.</summary>
    public void SetFocusDirection(Vector3 direction)
    {
        _streamer.SetLookDirection(direction);
    }

    /// <summary>Uses the generator instead of the chunks, so it works before the chunks there are loaded.</summary>
    public Vector3I GetSpawnPosition(Vector2I column) => TerrainGenerator.GetSpawnPosition(column);

    public BiomeDefinition GetBiome(Vector3I blockPosition) =>
        TerrainGenerator.GetBiome(blockPosition.X, blockPosition.Z);

    public bool IsLoaded(Vector3I blockPosition) => _map.IsLoaded(blockPosition);

    public bool IsEdited(Vector3I blockPosition) => _map.Edits.Contains(blockPosition);

    /// <summary>Returns air outside the loaded chunks.</summary>
    public BlockId GetBlock(Vector3I blockPosition) => _map.GetBlock(blockPosition);

    /// <summary>
    /// Returns false (and changes nothing) if the block's chunk isn't loaded.
    /// That's normal gameplay (e.g. building above the world), not an error.
    /// </summary>
    public bool SetBlock(Vector3I blockPosition, BlockId blockId) => _map.SetBlock(blockPosition, blockId);

    /// <summary>Removes a block. Leaves air, or water if there is water beside it. Returns false like SetBlock().</summary>
    public bool RemoveBlock(Vector3I blockPosition) => _map.RemoveBlock(blockPosition);

    public IReadOnlyList<Vector3I> ListBlocks(Vector3I chunkPosition, IReadOnlySet<BlockId> wanted) => _map.ListBlocks(chunkPosition, wanted);

    public Vector3I? FindNodeAnchor(Vector3I blockPosition) => NodeFootprint.FindAnchor(blockPosition, GetBlock);

    public Boulder? FindBoulder(Vector3I anchor) => _presenter.FindBoulder(anchor);

    public Vector3I FindNearestNodeAnchor(Vector3I blockPosition) =>
        TerrainGenerator.FindNearestNodeAnchor(blockPosition.X, blockPosition.Z);

    public bool IsSolid(Vector3I blockPosition) => BlockRegistry.GetType(GetBlock(blockPosition)).IsSolid;

    public bool IsWater(Vector3I blockPosition) => GetBlock(blockPosition) == BlockId.Water;

    /// <summary>Whether the player can aim at the block. This is the case for solid blocks, plants and doors.</summary>
    public bool IsTargetable(Vector3I blockPosition)
    {
        BlockId blockId = GetBlock(blockPosition);
        return BlockRegistry.GetType(blockId).IsSolid || BlockRegistry.GetShape(blockId) is BlockShape.Cross or BlockShape.Model;
    }

    /// <summary>The entry at this chunk position, or null. Only for debugging and tests.</summary>
    public ChunkEntry? GetChunkEntry(Vector3I chunkPosition) => _map.GetEntry(chunkPosition);

    public readonly record struct QueueStats(int Pending, int Running, int WaitingToApply)
    {
        public bool IsIdle => Pending + Running + WaitingToApply == 0;
    }

    public QueueStats GetQueueStats()
    {
        return new QueueStats(_queue.GetPendingCount(), _queue.GetRunningCount(), _presenter.GetWaitingCount());
    }

    public readonly record struct ChunkCounts(int Entries, int WithData, int WithNode, IReadOnlyDictionary<string, int> CountByState);

    /// <summary>Walks every entry: call it on demand, not every frame.</summary>
    public ChunkCounts CountChunks()
    {
        Dictionary<string, int> states = [];
        int withData = 0;
        int withNode = 0;
        foreach (ChunkEntry entry in _map.GetEntries())
        {
            string stateName = Enum.GetNames<ChunkState>()[(int)entry.State];
            states[stateName] = states.GetValueOrDefault(stateName, 0) + 1;
            if (entry.HasData())
            {
                withData += 1;
            }
            if (entry.Node != null)
            {
                withNode += 1;
            }
        }
        return new ChunkCounts(_map.Size(), withData, withNode, states);
    }

    public override void _Process(double delta)
    {
        _shaderSeconds = (_shaderSeconds + delta) % ShaderTimeRollover;
        RenderingServer.GlobalShaderParameterSet("world_seconds", _shaderSeconds);
        _streamer.ContinueScan(ScanBudgetUsec);
        _presenter.AddResults(_queue.GetCompleted(delta));
        _presenter.Apply(ApplyBudgetUsec);
        foreach (ChunkEntry entry in _map.TakeDirty())
        {
            _queue.RemeshChunk(entry);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (IsLoading && IsAreaReady())
        {
            IsLoading = false;
        }
    }

    /// <summary>
    /// The focus chunk and the one below have collision. Outside the world's layers, the nearest
    /// layer counts: above the top there's nothing to stand on, below the bottom the player falls
    /// (and Main respawns them) instead of being frozen.
    /// </summary>
    private bool IsAreaReady()
    {
        int layer = Mathf.Clamp(_focusChunk.Y, 0, WorldHeight - 1);
        Vector3I chunkPosition = new(_focusChunk.X, layer, _focusChunk.Z);
        if (!_map.IsReady(chunkPosition))
            return false;
        return layer == 0 || _map.IsReady(chunkPosition + Vector3I.Down);
    }
}
