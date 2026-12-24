using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// The work that is left on a construction site. It is updated after each block change instead of being computed
/// again, so that a town can have many sites.
/// </summary>
public class SiteTodo
{
    private readonly ConstructionSite _site;
    private readonly Func<Vector3I, BlockId> _getBlock;
    private readonly HashSet<Vector3I> _toClear = [];
    private readonly HashSet<Vector3I> _toPlace = [];

    /// <summary>The cells whose block must be removed first.</summary>
    public IReadOnlyCollection<Vector3I> ToClear => _toClear;
    public IReadOnlyCollection<Vector3I> ToPlace => _toPlace;

    /// <param name="getBlock">Reads the blocks of the world. The whole site must be loaded.</param>
    public SiteTodo(ConstructionSite site, Func<Vector3I, BlockId> getBlock)
    {
        _site = site;
        _getBlock = getBlock;
        foreach (Vector3I cell in site.Cells.Select(entry => entry.Key))
        {
            OnBlockChanged(cell);
        }
    }

    public void OnBlockChanged(Vector3I position)
    {
        Mark(_toClear, position, _site.NeedsClearing(position, _getBlock));
        Mark(_toPlace, position, _site.NeedsBlock(position, _getBlock));
    }

    private static void Mark(HashSet<Vector3I> cells, Vector3I position, bool isIn)
    {
        if (isIn)
        {
            cells.Add(position);
        }
        else
        {
            cells.Remove(position);
        }
    }
}
