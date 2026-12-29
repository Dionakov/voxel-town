using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Tells which resource nodes the miners of a town can work at, from where the chests are.</summary>
public static class MiningReach
{
    /// <summary>How close to a node a chest must be to count as an outpost, in blocks.</summary>
    private const int OutpostDistance = 12;
    private static readonly HashSet<StringName> MinedItems = StockGoals.LoadTasks().OfType<MineTask>().SelectMany(task => task.OutputItemIds).ToHashSet();
    /// <summary>The nodes that give something that miners look for.</summary>
    private static readonly HashSet<BlockId> NodeBlocks = BlockRegistry.BlockTypes
        .Where(type => type.ResourceNode != null && type.Drops.Any(drop => MinedItems.Contains(drop.ItemId)))
        .Select(type => type.Id)
        .ToHashSet();

    /// <summary>Whether miners go to this node, because one of the chests is close enough.</summary>
    public static bool Covers(IEnumerable<Vector3I> chests, Vector3I node) => chests.Any(chest => chest.DistanceTo(node) <= TownWork.WorkDistance);

    /// <summary>The kinds of nodes that miners can only reach thanks to this chest, such as iron.</summary>
    /// <param name="otherChests">The other chests of the town.</param>
    public static IReadOnlyList<StringName> ListNewKinds(IBlockSpace blocks, Vector3I chest, IReadOnlyCollection<Vector3I> otherChests)
    {
        ILookup<StringName, Vector3I> nodesByKind = ListNodes(blocks, chest, TownWork.WorkDistance);
        return nodesByKind.Where(nodes => !nodes.Any(node => Covers(otherChests, node))).Select(nodes => nodes.Key).ToList();
    }

    /// <summary>How many of the chests are right beside a node of this kind.</summary>
    public static int CountOutposts(IBlockSpace blocks, IEnumerable<Vector3I> chests, StringName kind) =>
        chests.Count(chest => ListNodes(blocks, chest, OutpostDistance).Contains(kind));

    private static ILookup<StringName, Vector3I> ListNodes(IBlockSpace blocks, Vector3I center, int maxDistance) => BlockSearch
        .FindAll(blocks, center, maxDistance, NodeBlocks)
        .ToLookup(position => BlockRegistry.GetType(blocks.GetBlock(position)).ResourceNode!.Kind);
}
