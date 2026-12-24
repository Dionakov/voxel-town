using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// What the 9 chunks above each other share: the ground and the features on it. It is built once and never
/// changes, so every layer can read it.
/// </summary>
/// <param name="Ground">The ground. The column indices below are defined there.</param>
/// <param name="GroundPatches">The block id by column index, where the ground isn't the usual surface block.</param>
/// <param name="RoadColumns">The indices of the columns where an old road is the surface block.</param>
/// <param name="GroundPlants">The block id by column index, for the plants on top of the ground.</param>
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
