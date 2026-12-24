using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Finds a likely place for an old chest: on the lowest floor or on the ground, and
/// against a wall if there is one.
/// </summary>
public static class OldChestSpot
{
    private static readonly Vector3I[] Sides = [Vector3I.Right, Vector3I.Left, Vector3I.Back, Vector3I.Forward];

    /// <summary>The position for the chest. Null if there is no space for it.</summary>
    /// <param name="plan">The plan of the landmark, whose blocks must already be drawn.</param>
    public static Vector3I? Find(LandmarkPlan plan, TerrainShape shape, SeededRandom rng)
    {
        HashSet<Vector3I> nodeCells = plan.NodeAnchors.SelectMany(NodeFootprint.GetCells).ToHashSet();
        // Use the lowest place, because the player couldn't reach a chest on top of a wall.
        List<Vector3I> best = plan.Blocks.Keys.Concat(plan.Blocks.Keys.Select(cell => cell + Vector3I.Up)).Distinct()
            .Where(cell => IsRoom(cell) && CountWalls(cell) < Sides.Length)
            .GroupBy(cell => (cell.Y, Walls: CountWalls(cell)))
            .MinBy(group => (group.Key.Y, -group.Key.Walls))?.ToList() ?? [];
        return best.Count > 0 ? best[rng.NextInt(0, best.Count - 1)] : null;

        bool IsRoom(Vector3I cell) =>
            IsClear(cell) && IsClear(cell + Vector3I.Up) && !nodeCells.Contains(cell) && (IsSolid(cell + Vector3I.Down) || IsOnGround(cell));

        int CountWalls(Vector3I cell) => Sides.Count(side => IsSolid(cell + side));

        bool IsClear(Vector3I cell) => plan.Blocks.TryGetValue(cell, out BlockId block)
            ? block == BlockId.Air
            : cell.Y > Terrain.WaterLevel && cell.Y >= shape.GetSurfaceHeight(cell.X, cell.Z);

        bool IsSolid(Vector3I cell) => plan.Blocks.TryGetValue(cell, out BlockId block) && BlockRegistry.GetType(block).IsSolid;

        bool IsOnGround(Vector3I cell) =>
            !plan.Blocks.ContainsKey(cell + Vector3I.Down) && cell.Y > Terrain.WaterLevel && shape.GetSurfaceHeight(cell.X, cell.Z) == cell.Y;
    }
}
