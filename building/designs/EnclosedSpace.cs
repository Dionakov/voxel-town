using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Finds the inside of a building with any number of rooms.</summary>
public static class EnclosedSpace
{
    private static readonly Vector3I[] Directions =
        [Vector3I.Up, Vector3I.Down, Vector3I.Left, Vector3I.Right, Vector3I.Forward, Vector3I.Back];

    /// <summary>The empty cells that can't be reached from outside the building.</summary>
    /// <param name="building">All the blocks of the building.</param>
    public static IEnumerable<Vector3I> Find(IEnumerable<Vector3I> building, Func<Vector3I, bool> isWall)
    {
        BlockBox box = BlockBox.Around(building);
        BlockBox around = new(box.First - Vector3I.One, box.Last + Vector3I.One);
        HashSet<Vector3I> outside = [around.First];
        Queue<Vector3I> toVisit = new(outside);
        while (toVisit.TryDequeue(out Vector3I cell))
        {
            foreach (Vector3I neighbor in Directions.Select(direction => cell + direction))
            {
                if (around.Contains(neighbor) && !isWall(neighbor) && outside.Add(neighbor))
                {
                    toVisit.Enqueue(neighbor);
                }
            }
        }
        return box.Cells.Where(cell => !outside.Contains(cell) && !isWall(cell));
    }
}
