using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Joined logs that touch enough leaves. A wall of logs isn't a tree, even with a branch against it.</summary>
public sealed record Tree(IReadOnlyList<Vector3I> Logs, IReadOnlyList<Vector3I> Leaves, TreeLoot Loot)
{
    public const int MinLeaves = 5;
    /// <summary>Sideways from the log it was looked for from.</summary>
    private const int MaxSpread = 4;
    private const int MaxLogs = 40;

    private static readonly int[] AroundZero = [-1, 0, 1];
    private static readonly Vector3I[] Around =
        (from x in AroundZero from y in AroundZero from z in AroundZero select new Vector3I(x, y, z)).ToArray();

    public IEnumerable<Vector3I> Blocks => Logs.Concat(Leaves);

    /// <summary>The lowest log.</summary>
    public Vector3I Base => Logs.MinBy(log => log.Y);

    /// <summary>Null if there's no tree there.</summary>
    /// <param name="log">Any log of the tree.</param>
    public static Tree? Find(Vector3I log, Func<Vector3I, BlockId> getBlock)
    {
        if (!GetType(log).IsTrunk)
            return null;
        List<Vector3I> logs = Spread([log], cell => GetType(cell).IsTrunk);
        List<Vector3I> leaves = Spread(logs, cell => GetType(cell).TreeLoot != null).Skip(logs.Count).ToList();
        if (logs.Count > MaxLogs || leaves.Count < MinLeaves)
            return null;
        return new Tree(logs, leaves, GetType(leaves[0]).TreeLoot!);

        BlockType GetType(Vector3I cell) => BlockRegistry.GetType(getBlock(cell));

        // From one block to the ones that touch it, corners included.
        List<Vector3I> Spread(IEnumerable<Vector3I> start, Func<Vector3I, bool> isPart)
        {
            List<Vector3I> found = [.. start];
            HashSet<Vector3I> known = [.. found];
            for (int index = 0; index < found.Count; index++)
            {
                foreach (Vector3I offset in Around)
                {
                    Vector3I cell = found[index] + offset;
                    Vector3I distance = (cell - log).Abs();
                    if (Mathf.Max(distance.X, distance.Z) <= MaxSpread && isPart(cell) && known.Add(cell))
                    {
                        found.Add(cell);
                    }
                }
            }
            return found;
        }
    }
}
