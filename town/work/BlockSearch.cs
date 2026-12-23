using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Looks for the nearest block of some kinds, chunk by chunk, from the center outwards.</summary>
public static class BlockSearch
{
    /// <param name="maxDistance">In blocks.</param>
    /// <param name="isGood">Asked from the nearest one on, because it can be slow.</param>
    public static Vector3I? FindNearest(IBlockSpace blocks, Vector3I center, int maxDistance, IReadOnlySet<BlockId> wanted, Func<Vector3I, bool> isGood)
    {
        PriorityQueue<Vector3I, int> found = new();
        foreach ((Vector3I chunk, int chunkDistance) in ListChunks(center, maxDistance))
        {
            // What was found before is nearer than anything in this chunk.
            if (FindGood(chunkDistance) is Vector3I nearest)
                return nearest;
            foreach (Vector3I position in blocks.ListBlocks(chunk, wanted))
            {
                int distance = (position - center).LengthSquared();
                if (distance <= maxDistance * maxDistance)
                {
                    found.Enqueue(position, distance);
                }
            }
        }
        return FindGood(int.MaxValue);

        Vector3I? FindGood(int belowDistance)
        {
            while (found.TryPeek(out Vector3I position, out int distance) && distance < belowDistance)
            {
                found.Dequeue();
                if (isGood(position))
                    return position;
            }
            return null;
        }
    }

    /// <summary>Nearest first, with the squared distance of their nearest block.</summary>
    private static IEnumerable<(Vector3I Chunk, int Distance)> ListChunks(Vector3I center, int maxDistance)
    {
        Vector3I first = WorldCoords.BlockToChunk(center - maxDistance * Vector3I.One);
        Vector3I last = WorldCoords.BlockToChunk(center + maxDistance * Vector3I.One);
        return (from x in Enumerable.Range(first.X, last.X - first.X + 1)
                from y in Enumerable.Range(first.Y, last.Y - first.Y + 1)
                from z in Enumerable.Range(first.Z, last.Z - first.Z + 1)
                let chunk = new Vector3I(x, y, z)
                let corner = WorldCoords.ChunkToBlock(chunk)
                let nearest = center.Clamp(corner, corner + (ChunkData.ChunkSize - 1) * Vector3I.One)
                let distance = (nearest - center).LengthSquared()
                where distance <= maxDistance * maxDistance
                orderby distance
                select (chunk, distance)).ToList();
    }
}
