using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// The blocks of a roof over an area of any shape. The roof rises by one level for each block from the edge of the area, so
/// an L-shaped area gets a roof with an inner corner.
/// </summary>
/// <param name="area">The columns that the roof covers, seen from above.</param>
public class RoofShape(IReadOnlySet<Vector2I> area, RoofStyle style)
{
    private static readonly Vector2I[] AlongX = [Vector2I.Left, Vector2I.Right];
    private static readonly Vector2I[] AlongZ = [Vector2I.Up, Vector2I.Down];
    private static readonly Vector2I[] Sides = [.. AlongZ, .. AlongX];
    private static readonly Vector2I[] Corners = [new(1, 1), new(1, -1), new(-1, 1), new(-1, -1)];

    /// <summary>The level of the top block of each column. 0 is the lowest one.</summary>
    private readonly Dictionary<Vector2I, int> _levels = FindLevels(area, style);

    /// <summary>How many levels the roof has if nothing makes it flatter.</summary>
    public int MaxLevels => _levels.Values.Max() + 1;

    /// <summary>
    /// The blocks of the roof, each with the direction in which it rises. The direction is null for the blocks that close the
    /// ends of a tent, below the slope.
    /// </summary>
    /// <param name="levels">How many levels to keep. With fewer than MaxLevels, the top is flat.</param>
    public IEnumerable<(Vector3I Cell, Vector3I? Uphill)> ListBlocks(int levels)
    {
        foreach (Vector2I column in area)
        {
            int top = GetLevel(column, levels);
            yield return (new Vector3I(column.X, top, column.Y), -ToBlocks(FindNearestSide(column)));
            foreach (int level in Enumerable.Range(0, top).Where(level => Sides.Any(side => IsOpen(column + side, side, level, levels))))
            {
                yield return (new Vector3I(column.X, level, column.Y), null);
            }
        }
    }

    /// <summary>
    /// Whether one could see below the roof from this column, at this level. A slope covers only half of its own level when seen
    /// from the end of a tent.
    /// </summary>
    private bool IsOpen(Vector2I column, Vector2I toColumn, int level, int levels) =>
        GetLevel(column, levels) < (GetSlopes(style).Contains(toColumn) ? level : level + 1);

    /// <summary>-1 outside of the area.</summary>
    private int GetLevel(Vector2I column, int levels) => _levels.TryGetValue(column, out int level) ? Mathf.Min(level, levels - 1) : -1;

    private static Dictionary<Vector2I, int> FindLevels(IReadOnlySet<Vector2I> area, RoofStyle style)
    {
        Vector2I[] neighbors = style == RoofStyle.AllSides ? [.. Sides, .. Corners] : GetSlopes(style);
        Dictionary<Vector2I, int> levels = [];
        HashSet<Vector2I> left = [.. area];
        for (int level = 0; left.Count > 0; level++)
        {
            List<Vector2I> edge = left.Where(column => neighbors.Any(neighbor => !left.Contains(column + neighbor))).ToList();
            foreach (Vector2I column in edge)
            {
                levels[column] = level;
            }
            left.ExceptWith(edge);
        }
        return levels;
    }

    /// <summary>The sides from which the roof rises.</summary>
    private static Vector2I[] GetSlopes(RoofStyle style) => style switch
    {
        RoofStyle.TentAlongX => AlongZ,
        RoofStyle.TentAlongZ => AlongX,
        _ => Sides,
    };

    private Vector2I FindNearestSide(Vector2I column) => GetSlopes(style).MinBy(side =>
    {
        int distance = 1;
        while (area.Contains(column + distance * side))
        {
            distance++;
        }
        return distance;
    });

    private static Vector3I ToBlocks(Vector2I side) => new(side.X, 0, side.Y);
}
