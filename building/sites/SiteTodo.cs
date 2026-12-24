using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>What is left to do on a construction site, kept up to date with each block that changes, so that a town can have many sites.</summary>
public class SiteTodo
{
    private readonly ConstructionSite _site;
    private readonly Func<Vector3I, BlockId> _getBlock;
    private readonly HashSet<Vector3I> _toClear = [];
    private readonly HashSet<Vector3I> _toPlace = [];

    /// <summary>Where something is in the way.</summary>
    public IReadOnlyCollection<Vector3I> ToClear => _toClear;
    public IReadOnlyCollection<Vector3I> ToPlace => _toPlace;

    /// <param name="getBlock">The whole site must be loaded.</param>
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
