using System;
using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>Keeps one node for each fixture of a kind that moves, so that the chunks don't draw it.</summary>
/// <param name="parent">Gets the nodes as children.</param>
public class FixtureNodes<T>(Node parent, string blockKey, Func<Vector3I, BlockType, T> create) where T : Node3D
{
    private readonly Dictionary<Vector3I, T> _nodes = [];

    public IReadOnlyDictionary<Vector3I, T> All => _nodes;

    /// <summary>Call once. It adds and removes nodes from then on.</summary>
    public void Follow(Fixtures fixtures)
    {
        foreach ((Vector3I position, BlockType type) in fixtures.All)
        {
            Add(position, type);
        }
        fixtures.Added += Add;
        fixtures.Removed += Remove;
    }

    private void Add(Vector3I position, BlockType type)
    {
        if (type.Key != blockKey)
            return;
        T node = create(position, type);
        _nodes[position] = node;
        parent.AddChild(node);
    }

    private void Remove(Vector3I position)
    {
        if (_nodes.Remove(position, out T? node))
        {
            node.QueueFree();
        }
    }
}
