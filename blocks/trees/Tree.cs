using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// A group of connected logs with enough leaves around it. A wall made of logs has too few
/// leaves, even if a branch touches it. Where the leaves of two trees touch, each leaf belongs to the nearest trunk.
/// </summary>
public sealed record Tree(IReadOnlyList<Vector3I> Logs, IReadOnlyList<Vector3I> Leaves, TreeLoot Loot)
{
    public const int MinLeaves = 5;
    /// <summary>How far from the first log to look for other blocks of the tree, horizontally and in blocks.</summary>
    private const int MaxSpread = 4;
    private const int MaxLogs = 40;

    private static readonly int[] AroundZero = [-1, 0, 1];
    private static readonly Vector3I[] Around =
        (from x in AroundZero from y in AroundZero from z in AroundZero select new Vector3I(x, y, z)).ToArray();

    public IEnumerable<Vector3I> Blocks => Logs.Concat(Leaves);

    /// <summary>The lowest log.</summary>
    public Vector3I Base => Logs.MinBy(log => log.Y);

    /// <summary>The smallest box around all the blocks.</summary>
    public Aabb Bounds => Blocks
        .Select(cell => new Aabb(cell, Vector3.One))
        .Aggregate((box, other) => box.Merge(other));

    /// <summary>The tree that this log or leaf block belongs to. Null if it isn't part of a tree.</summary>
    public static Tree? FindAround(Vector3I part, Func<Vector3I, BlockId> getBlock)
    {
        List<Vector3I> logs = Spread([part], center: part, MaxSpread, cell => GetType(cell).IsTreePart).Where(cell => GetType(cell).IsTrunk).ToList();
        return logs.Count > 0 ? Find(logs.MinBy(log => (log - part).LengthSquared()), getBlock) : null;

        BlockType GetType(Vector3I cell) => BlockRegistry.GetType(getBlock(cell));
    }

    /// <summary>The tree that this log belongs to. Null if it isn't part of a tree.</summary>
    /// <param name="log">Any log of the tree.</param>
    public static Tree? Find(Vector3I log, Func<Vector3I, BlockId> getBlock)
    {
        if (!GetType(log).IsTrunk)
            return null;
        List<Vector3I> logs = Spread([log], center: log, MaxSpread, cell => GetType(cell).IsTrunk);
        if (logs.Count > MaxLogs)
            return null;
        // A trunk that is nearer to one of the leaves is at most MaxSpread blocks away from that leaf.
        List<Vector3I> otherLogs = Spread(logs, center: log, 2 * MaxSpread, cell => GetType(cell).IsTreePart)
            .Skip(logs.Count)
            .Where(cell => GetType(cell).IsTrunk)
            .ToList();
        List<Vector3I> leaves = Spread(logs, center: log, MaxSpread, cell => GetType(cell).TreeLoot != null)
            .Skip(logs.Count)
            .Where(leaf => MeasureDistance(leaf, logs) <= MeasureDistance(leaf, otherLogs))
            .ToList();
        if (leaves.Count < MinLeaves)
            return null;
        return new Tree(logs, leaves, GetType(leaves[0]).TreeLoot!);

        BlockType GetType(Vector3I cell) => BlockRegistry.GetType(getBlock(cell));
    }

    /// <summary>The squared distance to the nearest of these logs. The largest possible number if there are none.</summary>
    private static int MeasureDistance(Vector3I leaf, IEnumerable<Vector3I> logs) =>
        logs.Select(log => (log - leaf).LengthSquared()).DefaultIfEmpty(int.MaxValue).Min();

    /// <summary>
    /// Finds all the connected blocks for which isPart is true, the nearest ones first. Blocks that only touch at a corner
    /// count as connected.
    /// </summary>
    /// <param name="center">The search stops maxSpread blocks away from it, horizontally.</param>
    private static List<Vector3I> Spread(IEnumerable<Vector3I> start, Vector3I center, int maxSpread, Func<Vector3I, bool> isPart)
    {
        List<Vector3I> found = [.. start];
        HashSet<Vector3I> known = [.. found];
        for (int index = 0; index < found.Count; index++)
        {
            foreach (Vector3I offset in Around)
            {
                Vector3I cell = found[index] + offset;
                Vector3I distance = (cell - center).Abs();
                if (Mathf.Max(distance.X, distance.Z) <= maxSpread && isPart(cell) && known.Add(cell))
                {
                    found.Add(cell);
                }
            }
        }
        return found;
    }
}
