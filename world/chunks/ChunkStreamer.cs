using System.Collections.Generic;
using System.Linq;
using System;
using Godot;

namespace VoxelTown;

/// <summary>Decides which chunks should be loaded around the focus. It doesn't touch nodes or block data.</summary>
public class ChunkStreamer
{
    public const int LookSectors = 16;
    public const double SectorAngle = Math.Tau / LookSectors;

    private readonly ChunkMap _map;
    private readonly ChunkQueue _queue;
    private readonly TerrainGenerator _generator;
    private readonly int _worldHeight;
    private int _unloadRadius;

    private Vector3I _center;
    private bool _isStarted;
    /// <summary>
    /// Column offsets (dx, dz) inside the view circle, cheapest first for the current look sector.
    /// The offsets never change, so each sector's order is sorted once, the first time it's needed.
    /// </summary>
    private List<Vector2I> _viewColumnOffsets = [];
    private readonly Dictionary<int, List<Vector2I>> _viewColumnOffsetsPerSector = [];
    private List<Vector2I> _unsortedViewColumnOffsets = [];
    private readonly double _lookWeight;
    private int _sector;
    private List<Vector2I> _unloadColumnOffsets = [];
    /// <summary>Progress of the scan of the view circle: next column offset index, -1 when done.</summary>
    private int _scanIndex = -1;
    private List<int> _scanLayers = [];
    private List<ChunkJob> _scanJobs = [];

    /// <summary>
    /// lookWeight: a column straight behind costs (1 + lookWeight) times its distance, one straight
    /// ahead just its distance. 0 = nearest first, whatever the look direction.
    /// </summary>
    public ChunkStreamer(ChunkMap map, ChunkQueue queue, TerrainGenerator generator, int loadRadius, int unloadRadius, int worldHeight, double lookWeight)
    {
        _map = map;
        _queue = queue;
        _generator = generator;
        _worldHeight = worldHeight;
        _lookWeight = lookWeight;
        SetRadii(loadRadius, unloadRadius);
    }

    private void SetRadii(int loadRadius, int unloadRadius)
    {
        _unloadRadius = unloadRadius;
        _unloadColumnOffsets = GetColumnOffsetsInCircle(unloadRadius);
        _unsortedViewColumnOffsets = GetColumnOffsetsInCircle(loadRadius);
        _viewColumnOffsetsPerSector.Clear();
        _viewColumnOffsets = GetViewColumnOffsets(_sector);
    }

    public Vector3I GetCenter() => _center;

    public bool IsScanning() => _scanIndex >= 0;

    /// <summary>Loads the chunks around the first center. Nothing is loaded yet, so there is nothing to unload.</summary>
    public void Start(Vector3I centerChunk)
    {
        _center = centerChunk;
        _isStarted = true;
        BeginScan();
    }

    /// <summary>
    /// Only the horizontal part of direction counts: chunks are loaded by column. Snapped to one of
    /// LookSectors directions, and the sector only changes once the look is well past its edge, so
    /// turning a little doesn't restart the scan every frame.
    /// </summary>
    public void SetLookDirection(Vector3 direction)
    {
        Vector2 horizontal = new Vector2(direction.X, direction.Z);
        if (horizontal.LengthSquared() < 0.0001f)
            return;
        double angle = horizontal.Angle();
        if (Mathf.Abs(Mathf.AngleDifference(angle, _sector * SectorAngle)) <= SectorAngle * 0.75)
            return;
        _sector = Mathf.PosMod(Rounding.RoundToInt(angle / SectorAngle), LookSectors);
        _viewColumnOffsets = GetViewColumnOffsets(_sector);
        if (_isStarted)
        {
            BeginScan();
        }
    }

    /// <summary>
    /// Moves the loaded area. Unloading is immediate (cheap: one ring of columns); loading is a
    /// scan of the view circle, spread over frames by ContinueScan().
    /// </summary>
    public void MoveTo(Vector3I newCenter)
    {
        Unload(_unloadColumnOffsets, _center, newCenter);
        _center = newCenter;
        BeginScan();
    }

    /// <summary>Changes the radius of the loaded area. Call it after Start().</summary>
    public void Resize(int loadRadius, int unloadRadius)
    {
        List<Vector2I> oldOffsets = _unloadColumnOffsets;
        SetRadii(loadRadius, unloadRadius);
        Unload(oldOffsets, _center, _center);
        BeginScan();
    }

    /// <summary>
    /// Visits up to budgetUsec worth of columns, queuing a GenerateAndMesh job for every chunk
    /// not loaded yet. When the whole circle is visited, the queue is replaced by the waiting jobs
    /// found, cheapest first: the ones of chunks that left the circle are dropped.
    /// </summary>
    public void ContinueScan(int budgetUsec)
    {
        if (_scanIndex < 0)
            return;
        long startUsec = (long)Time.GetTicksUsec();
        while (_scanIndex < _viewColumnOffsets.Count)
        {
            Vector2I offset = _viewColumnOffsets[_scanIndex];
            _scanIndex += 1;
            foreach (int layer in _scanLayers)
            {
                Vector3I chunkPosition = new Vector3I(_center.X + offset.X, layer, _center.Z + offset.Y);
                ChunkEntry? entry = _map.GetEntry(chunkPosition);
                if (entry == null)
                {
                    entry = _map.Add(chunkPosition);
                    _queue.GenerateAndMeshChunk(entry, _generator, _map.Edits);
                }
                if (entry.QueuedJob != null)
                {
                    _scanJobs.Add(entry.QueuedJob);
                }
            }
            if ((long)Time.GetTicksUsec() - startUsec >= budgetUsec)
                return;
        }
        _queue.ReplacePending(_scanJobs);
        _scanJobs = [];
        _scanIndex = -1;
    }

    private void BeginScan()
    {
        _scanLayers = GetLayersByDistance(_center.Y);
        _scanJobs = [];
        _scanIndex = 0;
    }

    /// <summary>
    /// Unloads the columns that were in the old unload circle but aren't in the current one.
    /// Every entry is inside the old circle, so this ring is all there is to remove.
    /// </summary>
    private void Unload(IReadOnlyList<Vector2I> oldOffsets, Vector3I oldCenter, Vector3I newCenter)
    {
        int unloadRadiusSquared = _unloadRadius * _unloadRadius;
        Vector2I newCenterColumn = new Vector2I(newCenter.X, newCenter.Z);
        foreach (Vector2I offset in oldOffsets)
        {
            Vector2I column = new Vector2I(oldCenter.X + offset.X, oldCenter.Z + offset.Y);
            if ((column - newCenterColumn).LengthSquared() <= unloadRadiusSquared)
                continue;
            for (int layer = 0; layer < _worldHeight; layer++)
            {
                _map.Remove(new Vector3I(column.X, layer, column.Y));
            }
        }
    }

    private List<int> GetLayersByDistance(int centerY)
    {
        List<int> layers = [.. Enumerable.Range(0, _worldHeight)];
        layers.Sort((a, b) => Mathf.Abs(a - centerY).CompareTo(Mathf.Abs(b - centerY)));
        return layers;
    }

    private List<Vector2I> GetViewColumnOffsets(int sector)
    {
        if (_viewColumnOffsetsPerSector.ContainsKey(sector))
        {
            return _viewColumnOffsetsPerSector[sector];
        }
        Vector2 look = Vector2.FromAngle((float)(sector * SectorAngle));
        Dictionary<Vector2I, double> costByOffset = [];
        foreach (Vector2I offset in _unsortedViewColumnOffsets)
        {
            costByOffset[offset] = GetLookCost(offset, look);
        }
        List<Vector2I> sorted = [.. _unsortedViewColumnOffsets];
        sorted.Sort((a, b) => costByOffset[a].CompareTo(costByOffset[b]));
        _viewColumnOffsetsPerSector[sector] = sorted;
        return sorted;
    }

    /// <summary>
    /// The distance, stretched by up to (1 + _lookWeight) as the column turns away from look:
    /// alignment goes from 1 (straight ahead) to -1 (straight behind).
    /// </summary>
    private double GetLookCost(Vector2I offset, Vector2 look)
    {
        double distance = ((Vector2)offset).Length();
        if (distance == 0.0)
            return 0.0;
        double alignment = ((Vector2)offset).Dot(look) / distance;
        return distance * (1.0 + _lookWeight * (1.0 - alignment) * 0.5);
    }

    private static List<Vector2I> GetColumnOffsetsInCircle(int radius)
    {
        List<Vector2I> offsets = [];
        for (int dx = -radius; dx < radius + 1; dx++)
        {
            for (int dz = -radius; dz < radius + 1; dz++)
            {
                if (dx * dx + dz * dz <= radius * radius)
                {
                    offsets.Add(new Vector2I(dx, dz));
                }
            }
        }
        return offsets;
    }
}
