using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// What the 9 chunks stacked at one place share: the ground and the features standing on it. Built once,
/// read by every layer, never changed after.
/// </summary>
/// <param name="Ground">The indices below are its column indices.</param>
/// <param name="GroundPatches">Block id by column index, instead of the surface block.</param>
/// <param name="RoadColumns">Column indices whose surface block is an old road.</param>
/// <param name="GroundPlants">Block id by column index, on top of the surface block.</param>
public record ColumnPlan(
    ColumnGround Ground,
    IReadOnlyList<NodePlan> Nodes,
    LandmarkPieces Landmarks,
    IReadOnlyDictionary<int, BlockId> GroundPatches,
    IReadOnlySet<int> RoadColumns,
    IReadOnlyList<TreePlan> Trees,
    IReadOnlyDictionary<int, BlockId> GroundPlants)
{
    /// <summary>Every block below this y is stone.</summary>
    public int LowestNonStone { get; } = Nodes.Concat(Landmarks.Nodes).Select(node => node.Anchor.Y)
        .Concat(Landmarks.Blocks.Keys.Select(block => block.Y))
        .Append(Ground.GetLowestNonStone())
        .Min();

    /// <summary>Every block above this y is air.</summary>
    public int HighestBlock { get; } = Landmarks.Blocks.Keys.Select(block => block.Y)
        .Append(Mathf.Max(Ground.Heights.Max(), Terrain.WaterLevel) + TreePlacer.MaxHeight)
        .Max();
}
