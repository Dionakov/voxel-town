using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>A closed space with walls, a floor and a roof. Doors and windows count as walls.</summary>
/// <param name="Cells">The cells inside the room, including those with furniture.</param>
/// <param name="Walls">The blocks that close the room, including the floor, the roof and the doors.</param>
public sealed record Room(IReadOnlySet<Vector3I> Cells, IReadOnlySet<Vector3I> Walls)
{
    /// <summary>A space with more cells than this counts as outdoors.</summary>
    private const int MaxCells = 600;

    private static readonly Vector3I[] Directions =
        [Vector3I.Up, Vector3I.Down, Vector3I.Left, Vector3I.Right, Vector3I.Forward, Vector3I.Back];

    /// <summary>The room around a cell. Null if the space around it isn't closed.</summary>
    public static Room? Find(Vector3I inside, Func<Vector3I, BlockId> getBlock)
    {
        HashSet<Vector3I> cells = [inside];
        HashSet<Vector3I> walls = [];
        Queue<Vector3I> toVisit = new([inside]);
        while (toVisit.TryDequeue(out Vector3I cell))
        {
            foreach (Vector3I neighbor in Directions.Select(direction => cell + direction))
            {
                if (IsWall(BlockRegistry.GetType(getBlock(neighbor))))
                {
                    walls.Add(neighbor);
                }
                else if (cells.Add(neighbor))
                {
                    toVisit.Enqueue(neighbor);
                }
            }
            if (cells.Count > MaxCells)
                return null;
        }
        // The search starts from the special block. If that block is a full cube, such as an oven, it was counted as a wall.
        walls.Remove(inside);
        return new Room(cells, walls);
    }

    /// <summary>The blocks that people walk on inside the room.</summary>
    public IEnumerable<Vector3I> Floor => Cells.Select(cell => cell + Vector3I.Down).Where(Walls.Contains);

    /// <summary>All the cells around the room, including the corners that Walls leaves out. Some of them can be empty.</summary>
    public IReadOnlySet<Vector3I> Shell => Cells
        .SelectMany(cell => new BlockBox(cell - Vector3I.One, cell + Vector3I.One).Cells)
        .Where(cell => !Cells.Contains(cell))
        .ToHashSet();

    public static bool IsWall(BlockType type) => type.IsBarrier || (type.IsSolid && type.Shape == BlockShape.Cube);
}
