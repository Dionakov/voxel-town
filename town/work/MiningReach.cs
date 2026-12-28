using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Tells which resource nodes the miners of a town can work at, from where the chests are.</summary>
public static class MiningReach
{
    private static readonly HashSet<BlockId> NodeBlocks = BlockRegistry.BlockTypes.Where(type => type.ResourceNode != null).Select(type => type.Id).ToHashSet();

    /// <summary>Whether miners go to this node, because one of the chests is close enough.</summary>
    public static bool Covers(IEnumerable<Vector3I> chests, Vector3I node) => chests.Any(chest => chest.DistanceTo(node) <= TownWork.WorkDistance);

    /// <summary>The kinds of nodes that miners can only reach thanks to this chest, such as iron.</summary>
    /// <param name="otherChests">The other chests of the town.</param>
    public static IReadOnlyList<StringName> ListNewKinds(IBlockSpace blocks, Vector3I chest, IReadOnlyCollection<Vector3I> otherChests)
    {
        ILookup<StringName, Vector3I> nodesByKind = ListNodes(blocks, chest);
        return nodesByKind.Where(nodes => !nodes.Any(node => Covers(otherChests, node))).Select(nodes => nodes.Key).ToList();
    }

    private static ILookup<StringName, Vector3I> ListNodes(IBlockSpace blocks, Vector3I chest) => BlockSearch
        .FindAll(blocks, chest, TownWork.WorkDistance, NodeBlocks)
        .ToLookup(position => BlockRegistry.GetType(blocks.GetBlock(position)).ResourceNode!.Kind);
}
