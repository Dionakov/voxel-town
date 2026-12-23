using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>Main thread only.</summary>
public class ChunkMap
{
    private readonly Dictionary<Vector3I, ChunkEntry> _entries = [];

    /// <summary>
    /// The player's edits: the difference with the terrain generator's output. Outlives the entries.
    /// Chunk position -> {edit index -> block id}. Only the chunk owning a block records it; the
    /// copies in the neighbors' padding are derived from it. The inner dictionaries are never
    /// modified in place (copy, change, replace), so a job can hold them without a Mutex.
    /// </summary>
    private Dictionary<Vector3I, Dictionary<int, int>> _edits = [];
    private int _editRevision;
    private readonly HashSet<ChunkEntry> _dirty = [];

    /// <summary>
    /// Edit index: 0..4095 over the 16³ chunk. Not ChunkData.CoordsToIndex(), which indexes the
    /// 18³ padded array.
    /// </summary>
    public static int LocalToEditIndex(Vector3I localPosition) =>
        localPosition.Y + localPosition.X * ChunkData.ChunkSize + localPosition.Z * ChunkData.ChunkSize * ChunkData.ChunkSize;

    public static Vector3I EditIndexToLocal(int index)
    {
        int y = index % ChunkData.ChunkSize;
        int x = (index / ChunkData.ChunkSize) % ChunkData.ChunkSize;
        int z = index / (ChunkData.ChunkSize * ChunkData.ChunkSize);
        return new Vector3I(x, y, z);
    }

    /// <summary>
    /// Also applies the neighbors' edits that fall in data's padding.
    /// Pure function on its arguments: safe on a worker. data must be the caller's own copy.
    /// </summary>
    public static void ApplyEdits(ChunkData data, Dictionary<Vector3I, Dictionary<int, int>> editsAround)
    {
        foreach (Vector3I offset in editsAround.Keys)
        {
            Dictionary<int, int> chunkEdits = editsAround[offset];
            Vector3I offsetBlocks = offset * ChunkData.ChunkSize;
            foreach (int index in chunkEdits.Keys)
            {
                // The neighbor's local x = 15 is this chunk's x = -1.
                Vector3I localPosition = EditIndexToLocal(index) + offsetBlocks;
                if (ChunkData.AreCoordsOutOfBounds(localPosition))
                    continue;
                // Nodes are permanent: an old edit where a node now stands is dropped.
                if (BlockRegistry.IsNodePart(data.GetBlock(localPosition)))
                    continue;
                data.SetBlock(localPosition, chunkEdits[index]);
            }
        }
    }

    /// <summary>For saving. Don't modify it.</summary>
    public Dictionary<Vector3I, Dictionary<int, int>> GetEdits() => _edits;

    /// <summary>Call before any chunk is queued.</summary>
    public void SetEdits(Dictionary<Vector3I, Dictionary<int, int>> edits)
    {
        _edits = edits;
        _editRevision += 1;
    }

    public int GetEditRevision() => _editRevision;

    /// <summary>
    /// References to the inner dictionaries, not copies: they're never modified in place, so this
    /// is a valid snapshot.
    /// </summary>
    public Dictionary<Vector3I, Dictionary<int, int>> GetEditsAround(Vector3I chunkPosition)
    {
        Dictionary<Vector3I, Dictionary<int, int>> editsAround = [];
        if (_edits.Count == 0)
            return editsAround;
        for (int dx = -1; dx < 2; dx++)
        {
            for (int dy = -1; dy < 2; dy++)
            {
                for (int dz = -1; dz < 2; dz++)
                {
                    Vector3I offset = new Vector3I(dx, dy, dz);
                    Dictionary<int, int> chunkEdits = _edits.GetValueOrDefault(chunkPosition + offset);
                    if (chunkEdits != null)
                    {
                        editsAround[offset] = chunkEdits;
                    }
                }
            }
        }
        return editsAround;
    }

    /// <summary>
    /// A chunk whose job result is older than the store (an edit touched its padding while it was
    /// generating): applies the store again on the main thread and queues a re-mesh.
    /// </summary>
    public void ApplyLateEdits(ChunkEntry entry)
    {
        entry.HasStaleEdits = false;
        ChunkData data = entry.Data.Duplicate();
        ApplyEdits(data, GetEditsAround(entry.Position));
        entry.ReplaceData(data);
        _dirty.Add(entry);
    }

    public int Size() => _entries.Count;

    public ChunkEntry GetEntry(Vector3I chunkPosition) => _entries.GetValueOrDefault(chunkPosition);

    /// <summary>A copy: safe to iterate while entries are added or removed.</summary>
    public List<ChunkEntry> GetEntries()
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
        ChunkEntry entry = _entries.GetValueOrDefault(chunkPosition);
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
        ChunkEntry entry = _entries.GetValueOrDefault(chunkPosition);
        return entry != null && entry.IsReady();
    }

    public bool IsLoaded(Vector3I blockPosition)
    {
        ChunkEntry entry = _entries.GetValueOrDefault(WorldCoords.BlockToChunk(blockPosition));
        return entry != null && entry.HasData();
    }

    /// <summary>Returns air outside the loaded chunks.</summary>
    public int GetBlock(Vector3I blockPosition)
    {
        ChunkEntry entry = _entries.GetValueOrDefault(WorldCoords.BlockToChunk(blockPosition));
        // Data is what counts, not the mesh: a chunk being re-meshed after an edit is still solid.
        if (entry == null || !entry.HasData())
            return BlockRegistry.AirId;
        return entry.Data.GetBlock(WorldCoords.BlockToLocal(blockPosition));
    }

    /// <summary>
    /// Returns false (and changes nothing) if the block's chunk isn't loaded, or if the block is
    /// part of a resource node. That's normal gameplay (e.g. building above the world), not an error.
    /// </summary>
    public bool SetBlock(Vector3I blockPosition, int blockId)
    {
        Vector3I chunkPosition = WorldCoords.BlockToChunk(blockPosition);
        ChunkEntry entry = _entries.GetValueOrDefault(chunkPosition);
        if (entry == null || !entry.HasData())
            return false;

        Vector3I localPosition = WorldCoords.BlockToLocal(blockPosition);
        int currentId = entry.Data.GetBlock(localPosition);
        if (currentId == blockId)
            return true;
        if (BlockRegistry.IsNodePart(currentId))
            return false;

        Edit(entry, localPosition, blockId);
        StoreEdit(chunkPosition, localPosition, blockId);

        // The block is also in the padding of every neighbor touching it: 1 on a face, 3 on an edge, 7 on a corner.
        foreach (Vector3I offset in GetNeighborOffsets(localPosition))
        {
            ChunkEntry neighbor = _entries.GetValueOrDefault(chunkPosition + offset);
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

        Vector3I above = blockPosition + Vector3I.Up;
        if (BlockRegistry.IsPlant(GetBlock(above)) && !BlockRegistry.GetType(blockId).IsSolid)
        {
            SetBlock(above, BlockRegistry.AirId);
        }

        return true;
    }

    public bool RemoveBlock(Vector3I blockPosition) => SetBlock(blockPosition, GetBlockFilling(blockPosition));

    /// <summary>Water doesn't flow, but it fills an empty space beside or below it.</summary>
    private int GetBlockFilling(Vector3I emptyPosition)
    {
        foreach (Vector3I direction in new Vector3I[] { Vector3I.Up, Vector3I.Left, Vector3I.Right, Vector3I.Forward, Vector3I.Back })
        {
            if (GetBlock(emptyPosition + direction) == BlockRegistry.WaterId)
                return BlockRegistry.WaterId;
        }
        return BlockRegistry.AirId;
    }

    /// <summary>Copy, change, replace: a job may hold the previous dictionary.</summary>
    private void StoreEdit(Vector3I chunkPosition, Vector3I localPosition, int blockId)
    {
        Dictionary<int, int> chunkEdits = new(_edits.GetValueOrDefault(chunkPosition, []));
        // Not detected: putting back the generated block still counts as an edit (harmless).
        chunkEdits[LocalToEditIndex(localPosition)] = blockId;
        _edits[chunkPosition] = chunkEdits;
        _editRevision += 1;
    }

    /// <summary>
    /// Edited chunks since the last call, to re-mesh. Dirty is cleared now, when the mesh job takes
    /// its snapshot, not when the mesh comes back: an edit made while the job runs dirties the chunk
    /// again, so another job follows.
    /// </summary>
    public List<ChunkEntry> TakeDirty()
    {
        List<ChunkEntry> dirty = [];
        if (_dirty.Count == 0)
            return dirty;
        dirty = [.. _dirty];
        _dirty.Clear();
        return dirty;
    }

    private void Edit(ChunkEntry entry, Vector3I localPosition, int blockId)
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
