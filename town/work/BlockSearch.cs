using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Finds the nearest block of the wanted types, by searching the chunks from the nearest to the farthest.</summary>
public static class BlockSearch
{
    /// <param name="maxDistance">In blocks.</param>
    /// <param name="isGood">An extra condition on the position. It can be slow, so it is only checked on one block after the other, the nearest first.</param>
    public static Vector3I? FindNearest(IBlockSpace blocks, Vector3I center, int maxDistance, IReadOnlySet<BlockId> wanted, Func<Vector3I, bool> isGood)
    {
        PriorityQueue<Vector3I, int> found = new();
        foreach ((Vector3I chunk, int chunkDistance) in ListChunks(center, maxDistance))
        {
            // Every block of this chunk and the next ones is at least this far away, so a block found
            // nearer than that is the nearest one.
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

    /// <summary>Every block of the wanted types within maxDistance, in no particular order.</summary>
    public static IEnumerable<Vector3I> FindAll(IBlockSpace blocks, Vector3I center, int maxDistance, IReadOnlySet<BlockId> wanted) => ListChunks(center, maxDistance)
        .SelectMany(chunk => blocks.ListBlocks(chunk.Chunk, wanted))
        .Where(position => (position - center).LengthSquared() <= maxDistance * maxDistance);

    /// <summary>
    /// The chunks within maxDistance, nearest first. The distance is squared, and measured to
    /// the nearest block of the chunk.
    /// </summary>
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
