using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>
/// Divides the columns of the world into square cells. A feature is planned once per cell, using only the seed
/// and the cell. Every chunk that needs the feature therefore plans the same one.
/// </summary>
public readonly record struct CellGrid(int CellSize)
{
    public Vector2I GetCell(Vector2I column) =>
        new(Mathf.FloorToInt(column.X / (double)CellSize), Mathf.FloorToInt(column.Y / (double)CellSize));

    /// <summary>The cells that contain the columns of a rectangle. Both corners are included.</summary>
    public IEnumerable<Vector2I> GetCells(Vector2I firstColumn, Vector2I lastColumn)
    {
        Vector2I firstCell = GetCell(firstColumn);
        Vector2I lastCell = GetCell(lastColumn);
        for (int z = firstCell.Y; z <= lastCell.Y; z++)
        {
            for (int x = firstCell.X; x <= lastCell.X; x++)
            {
                yield return new Vector2I(x, z);
            }
        }
    }
}
