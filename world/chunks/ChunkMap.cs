using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>The loaded chunks, and the access to their blocks. Main thread only.</summary>
public class ChunkMap
{
    /// <summary>Raised with the position of a block that was replaced by another one. Loading a chunk doesn't raise it.</summary>
    public event Action<Vector3I>? BlockChanged;

    private readonly Dictionary<Vector3I, ChunkEntry> _entries = [];

    /// <summary>
    /// All the player's changes, including those in chunks that aren't loaded. Each edit
    /// replaces this object with a new one.
    /// </summary>
    public WorldEdits Edits { get; set; } = WorldEdits.None;
    private readonly HashSet<ChunkEntry> _dirty = [];

    /// <summary>
    /// A chunk whose job result is older than the store (an edit touched its padding while it was
    /// generating): applies the store again on the main thread and queues a re-mesh.
    /// </summary>
    public void ApplyLateEdits(ChunkEntry entry)
    {
        entry.HasStaleEdits = false;
        if (!entry.HasData())
            return;
        entry.ReplaceData(Edits.ApplyTo(entry.Data, entry.Position));
        _dirty.Add(entry);
    }

    public int Size() => _entries.Count;

    public ChunkEntry? GetEntry(Vector3I chunkPosition) => _entries.GetValueOrDefault(chunkPosition);

    /// <summary>A copy: safe to iterate while entries are added or removed.</summary>
    public IReadOnlyList<ChunkEntry> GetEntries()
    {
        List<ChunkEntry> entries = [.. _entries.Values];
        return entries;
    }

    public ChunkEntry Add(Vector3I chunkPosition)
    {
        ChunkEntry entry = new(chunkPosition);
        _entries[chunkPosition] = entry;
        return entry;
    }

    public void Remove(Vector3I chunkPosition)
    {
        ChunkEntry? entry = _entries.GetValueOrDefault(chunkPosition);
        if (entry == null)
            return;
        entry.Unload();
        _dirty.Remove(entry);
        _entries.Remove(chunkPosition);
    }

    /// <summary>
    /// False for a job result whose chunk was unloaded, or unloaded and loaded again (a new entry
    /// at the same position): compares the entry object, not just the position.
    /// </summary>
    public bool IsCurrent(ChunkEntry entry) => !entry.IsUnloaded && _entries.GetValueOrDefault(entry.Position) == entry;

    public bool IsReady(Vector3I chunkPosition)
    {
        ChunkEntry? entry = _entries.GetValueOrDefault(chunkPosition);
        return entry != null && entry.IsReady();
    }

    public bool IsLoaded(Vector3I blockPosition)
    {
        ChunkEntry? entry = _entries.GetValueOrDefault(WorldCoords.BlockToChunk(blockPosition));
        return entry != null && entry.HasData();
    }

    /// <summary>Returns air outside the loaded chunks.</summary>
    public BlockId GetBlock(Vector3I blockPosition)
    {
        ChunkEntry? entry = _entries.GetValueOrDefault(WorldCoords.BlockToChunk(blockPosition));
        // Data is what counts, not the mesh: a chunk being re-meshed after an edit is still solid.
        if (entry == null || !entry.HasData())
            return BlockId.Air;
        return entry.Data.GetBlock(WorldCoords.BlockToLocal(blockPosition));
    }

    /// <summary>The positions of all the blocks of the wanted types in one chunk. Empty if the chunk isn't loaded.</summary>
    public IReadOnlyList<Vector3I> ListBlocks(Vector3I chunkPosition, IReadOnlySet<BlockId> wanted)
    {
        ChunkEntry? entry = _entries.GetValueOrDefault(chunkPosition);
        if (entry == null || !entry.HasData() || entry.Data.IsEmpty())
            return [];
        return entry.Data.ListBlocks(wanted).Select(local => WorldCoords.ChunkToBlock(chunkPosition) + local).ToList();
    }

    /// <summary>
    /// Returns false (and changes nothing) if the block's chunk isn't loaded, or if the block is
    /// part of a resource node. That's normal gameplay (e.g. building above the world), not an error.
    /// </summary>
    public bool SetBlock(Vector3I blockPosition, BlockId blockId)
    {
        Vector3I chunkPosition = WorldCoords.BlockToChunk(blockPosition);
        ChunkEntry? entry = _entries.GetValueOrDefault(chunkPosition);
        if (entry == null || !entry.HasData())
            return false;

        Vector3I localPosition = WorldCoords.BlockToLocal(blockPosition);
        BlockId currentId = entry.Data.GetBlock(localPosition);
        if (currentId == blockId)
            return true;
        if (BlockRegistry.IsNodePart(currentId))
            return false;

        Edit(entry, localPosition, blockId);
        Edits = Edits.With(chunkPosition, localPosition, blockId);

        // The block is also in the padding of every neighbor touching it: 1 on a face, 3 on an edge, 7 on a corner.
        foreach (Vector3I offset in GetNeighborOffsets(localPosition))
        {
            ChunkEntry? neighbor = _entries.GetValueOrDefault(chunkPosition + offset);
            // Missing: above/below the world or not loaded. The store has the edit for when it loads.
            if (neighbor == null)
                continue;
            // Still generating: its job's snapshot is older than this edit. Fixed when it arrives.
            if (!neighbor.HasData())
            {
                neighbor.HasStaleEdits = true;
                continue;
            }
            // local 0 seen from the -1 neighbor is its padding at 16; local 15 from the +1 neighbor is -1.
            Edit(neighbor, localPosition - offset * ChunkData.ChunkSize, blockId);
        }

        BlockChanged?.Invoke(blockPosition);
        Vector3I above = blockPosition + Vector3I.Up;
        if (BlockRegistry.IsPlant(GetBlock(above)) && !BlockRegistry.GetType(blockId).IsSolid)
        {
            SetBlock(above, BlockId.Air);
        }

        return true;
    }

    public bool RemoveBlock(Vector3I blockPosition) => SetBlock(blockPosition, GetBlockFilling(blockPosition));

    /// <summary>
    /// What fills the space of a removed block: water if there is some above or beside it, or else air. The
    /// water doesn't flow any farther.
    /// </summary>
    private BlockId GetBlockFilling(Vector3I emptyPosition)
    {
        foreach (Vector3I direction in new Vector3I[] { Vector3I.Up, Vector3I.Left, Vector3I.Right, Vector3I.Forward, Vector3I.Back })
        {
            if (GetBlock(emptyPosition + direction) == BlockId.Water)
                return BlockId.Water;
        }
        return BlockId.Air;
    }

    /// <summary>
    /// Edited chunks since the last call, to re-mesh. Dirty is cleared now, when the mesh job takes
    /// its snapshot, not when the mesh comes back: an edit made while the job runs dirties the chunk
    /// again, so another job follows.
    /// </summary>
    public IReadOnlyList<ChunkEntry> TakeDirty()
    {
        List<ChunkEntry> dirty = [];
        if (_dirty.Count == 0)
            return dirty;
        dirty = [.. _dirty];
        _dirty.Clear();
        return dirty;
    }

    private void Edit(ChunkEntry entry, Vector3I localPosition, BlockId blockId)
    {
        entry.SetBlock(localPosition, blockId);
        _dirty.Add(entry);
    }

    /// <summary>Offsets of the neighbor chunks whose padding contains this local position.</summary>
    private static List<Vector3I> GetNeighborOffsets(Vector3I localPosition)
    {
        List<int[]> offsetsPerAxis = [];
        for (int axis = 0; axis < 3; axis++)
        {
            List<int> axisOffsets = [0];
            if (localPosition[axis] == 0)
            {
                axisOffsets.Add(-1);
            }
            else if (localPosition[axis] == ChunkData.ChunkSize - 1)
            {
                axisOffsets.Add(1);
            }
            offsetsPerAxis.Add(axisOffsets.ToArray());
        }

        List<Vector3I> offsets = [];
        foreach (int offsetX in offsetsPerAxis[0])
        {
            foreach (int offsetY in offsetsPerAxis[1])
            {
                foreach (int offsetZ in offsetsPerAxis[2])
                {
                    Vector3I offset = new Vector3I(offsetX, offsetY, offsetZ);
                    if (offset != Vector3I.Zero)
                    {
                        offsets.Add(offset);
                    }
                }
            }
        }
        return offsets;
    }
}
