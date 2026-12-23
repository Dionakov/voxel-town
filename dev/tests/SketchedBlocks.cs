using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>
/// Blocks for the walking tests, drawn from the side: one string per layer, from top to bottom, and x
/// goes right. '#' is solid, '~' is water, anything else is air. The last layer is at y = 0, and the
/// drawing is repeated for each z from 0 to depth - 1.
/// </summary>
public class SketchedBlocks
{
    private readonly HashSet<Vector3I> _solid = [];
    private readonly HashSet<Vector3I> _water = [];

    public SketchedBlocks(int depth, params string[] layers)
    {
        for (int layer = 0; layer < layers.Length; layer++)
        {
            for (int x = 0; x < layers[layer].Length; x++)
            {
                for (int z = 0; z < depth; z++)
                {
                    Set(new Vector3I(x, layers.Length - 1 - layer, z), layers[layer][x]);
                }
            }
        }
        Grid = new WalkGrid(_solid.Contains, _water.Contains);
    }

    /// <summary>Sees the changes made with Set().</summary>
    public WalkGrid Grid { get; }

    public void Set(Vector3I cell, char symbol)
    {
        _solid.Remove(cell);
        _water.Remove(cell);
        if (symbol == '#')
        {
            _solid.Add(cell);
        }
        else if (symbol == '~')
        {
            _water.Add(cell);
        }
    }
}
