using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Finds what a roof should cover: how high the walls below it are, and which columns they surround.</summary>
/// <param name="isWall">Whether a cell has a block of a building, or will have one.</param>
public class RoofBase(Func<Vector3I, bool> isWall)
{
    private static readonly Vector2I[] Sides = [Vector2I.Left, Vector2I.Right, Vector2I.Up, Vector2I.Down];

    /// <summary>
    /// The height of the lowest level of the roof: on top of the highest layer that goes around most of the box. Null if there
    /// are no walls yet.
    /// </summary>
    /// <param name="layer">The corners of the roof, at the height of the block that the player clicked.</param>
    public int? FindBottom(BlockBox layer, int maxHeight)
    {
        // On the ground, the clicked layer can be a floor. On a wall or a flat roof, it is already the top.
        int lowest = isWall(layer.First + Vector3I.Down) || isWall(layer.Last + Vector3I.Down) ? 0 : 1;
        int halfwayAround = layer.Size.X + layer.Size.Z - 2;
        return Enumerable.Range(lowest, maxHeight - lowest)
            .Reverse()
            .Where(height => layer.Cells.Count(cell => isWall(cell + height * Vector3I.Up)) >= Math.Max(halfwayAround, 2))
            .Select(height => (int?)(layer.First.Y + height + 1))
            .FirstOrDefault();
    }

    /// <summary>
    /// The columns to cover. They follow the walls below if these fill the box from side to side, for example for an L-shaped
    /// building. Otherwise, it is the whole box, so the player can choose a larger one to have the roof stick out.
    /// </summary>
    public IReadOnlySet<Vector2I> FindArea(BlockBox box)
    {
        HashSet<Vector2I> whole = [.. from cell in (box with { Last = box.Last with { Y = box.First.Y } }).Cells select new Vector2I(cell.X, cell.Z)];
        HashSet<Vector2I> walls = [.. whole.Where(column => isWall(new Vector3I(column.X, box.First.Y - 1, column.Y)))];
        bool fillsBox = walls.Count > 0
            && walls.Min(wall => wall.X) == box.First.X && walls.Max(wall => wall.X) == box.Last.X
            && walls.Min(wall => wall.Y) == box.First.Z && walls.Max(wall => wall.Y) == box.Last.Z;
        if (!fillsBox)
            return whole;
        HashSet<Vector2I> area = [.. whole.Except(FindOutside(whole, walls))];
        // Walls with a gap surround nothing.
        return area.Any(column => Sides.All(side => area.Contains(column + side))) ? area : whole;
    }

    /// <summary>The columns of the box that can be reached from outside without crossing a wall.</summary>
    private static HashSet<Vector2I> FindOutside(HashSet<Vector2I> whole, HashSet<Vector2I> walls)
    {
        HashSet<Vector2I> outside = [.. whole.Where(column => !walls.Contains(column) && Sides.Any(side => !whole.Contains(column + side)))];
        Queue<Vector2I> toVisit = new(outside);
        while (toVisit.TryDequeue(out Vector2I column))
        {
            foreach (Vector2I next in Sides.Select(side => column + side).Where(next => whole.Contains(next) && !walls.Contains(next) && outside.Add(next)))
            {
                toVisit.Enqueue(next);
            }
        }
        return outside;
    }
}
