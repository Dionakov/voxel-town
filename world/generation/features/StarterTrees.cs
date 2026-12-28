using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Plans the apple trees near the start of every world, so that the player quickly finds food.</summary>
public static class StarterTrees
{
    private const int Count = 2;
    private const double MaxBlocksFromCenter = 28.0;
    /// <summary>The player starts at the center, and must not be stuck in a tree.</summary>
    private const double MinBlocksFromCenter = 10.0;
    private const double MinBlocksApart = 10.0;
    private const int SpotsTried = 400;
    private const int Salt = 0x3a71;
    private static readonly TreeSpecies AppleTree = GD.Load<TreeSpecies>("res://world/generation/features/trees/apple_tree.tres");

    public static IReadOnlyList<TreePlan> Plan(int noiseSeed, TerrainShape shape, NodePlacer nodes)
    {
        SeededRandom rng = new((uint)GD.Hash(new Vector2I(noiseSeed, Salt)));
        List<TreePlan> trees = [];
        for (int spotIndex = 0; spotIndex < SpotsTried && trees.Count < Count; spotIndex++)
        {
            float angle = rng.NextFloat(0.0f, (float)Math.Tau);
            float distance = rng.NextFloat((float)MinBlocksFromCenter, (float)MaxBlocksFromCenter);
            int trunkHeight = rng.NextInt(AppleTree.MinTrunkHeight, AppleTree.MaxTrunkHeight);
            Vector2I column = (Vector2I)(Vector2.FromAngle(angle) * distance).RoundHalfAwayFromZero();
            int height = shape.GetSurfaceHeight(column.X, column.Y);
            bool canGrow = height > Terrain.WaterLevel
                && shape.GetBiome(column.X, column.Y).AllowsTreeAt(height)
                && !nodes.PlanNodesNearChunk(column, TreePlacer.NodeClearance).Any(node => node.IsFootprintWithin(TreePlacer.NodeClearance, column))
                && trees.All(tree => tree.Column.DistanceTo(column) >= MinBlocksApart);
            if (canGrow)
            {
                trees.Add(new TreePlan(new Vector3I(column.X, height, column.Y), AppleTree, trunkHeight));
            }
        }
        return trees;
    }
}
