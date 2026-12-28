using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Remembers the resource nodes that the player came close to, to show them on the map.</summary>
public class FoundNodes(IBlockSpace blocks, Func<Vector3> getPlayerPosition)
{
    /// <summary>How close the player must come to find a node, in blocks.</summary>
    private const int FindDistance = 24;
    private const double SecondsBetweenSearches = 1.0;
    private static readonly HashSet<BlockId> NodeBlocks = BlockRegistry.BlockTypes.Where(type => type.ResourceNode != null).Select(type => type.Id).ToHashSet();

    public event Action<ResourceNodeType>? Found;

    private readonly Dictionary<Vector3I, BlockType> _nodes = [];
    private double _secondsToSearch;

    /// <summary>The nodes found so far, by the position of their lowest corner.</summary>
    public IEnumerable<(Vector3I Position, ResourceNodeType Node)> All => _nodes.Select(entry => (entry.Key, entry.Value.ResourceNode!));

    public void Tick(double delta)
    {
        _secondsToSearch -= delta;
        if (_secondsToSearch > 0.0)
            return;
        _secondsToSearch = SecondsBetweenSearches;
        foreach (Vector3I position in BlockSearch.FindAll(blocks, WorldCoords.WorldToBlock(getPlayerPosition()), FindDistance, NodeBlocks))
        {
            BlockType type = BlockRegistry.GetType(blocks.GetBlock(position));
            if (_nodes.TryAdd(position, type))
            {
                Found?.Invoke(type.ResourceNode!);
            }
        }
    }

    /// <summary>The key of the block of each node, by position.</summary>
    public IReadOnlyDictionary<Vector3I, string> GetState() => _nodes.ToDictionary(entry => entry.Key, entry => entry.Value.Key.ToString());

    public void Restore(IReadOnlyDictionary<Vector3I, string> state)
    {
        foreach ((Vector3I position, string blockKey) in state)
        {
            _nodes[position] = BlockRegistry.GetByKey(blockKey);
        }
    }
}
