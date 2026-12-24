using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>A closed space: walls, a roof and a floor, with doors and windows as part of the walls.</summary>
/// <param name="Cells">The inside, furniture included.</param>
/// <param name="Walls">What closes it, doors included.</param>
public sealed record Room(IReadOnlySet<Vector3I> Cells, IReadOnlySet<Vector3I> Walls)
{
    /// <summary>Past this many cells it counts as outdoors.</summary>
    public const int MaxCells = 600;

    private static readonly Vector3I[] Directions =
        [Vector3I.Up, Vector3I.Down, Vector3I.Left, Vector3I.Right, Vector3I.Forward, Vector3I.Back];

    /// <summary>Null when it's open somewhere.</summary>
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
        // The special block itself can be a full block, such as an oven.
        walls.Remove(inside);
        return new Room(cells, walls);
    }

    /// <summary>The blocks people walk on.</summary>
    public IEnumerable<Vector3I> Floor => Cells.Select(cell => cell + Vector3I.Down).Where(Walls.Contains);

    /// <summary>The walls and the corners between them, whatever is there.</summary>
    public IReadOnlySet<Vector3I> Shell => Cells
        .SelectMany(cell => new BlockBox(cell - Vector3I.One, cell + Vector3I.One).Cells)
        .Where(cell => !Cells.Contains(cell))
        .ToHashSet();

    public static bool IsWall(BlockType type) => type.IsBarrier || (type.IsSolid && type.Shape == BlockShape.Cube);
}
