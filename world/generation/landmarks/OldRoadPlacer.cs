using System.Collections.Generic;
using System.Linq;
using System;
using Godot;

namespace VoxelTown;

/// <summary>
/// Worn gravel roads between places people built, so finding one leads to the next. They stop at
/// the water: the bridges are gone.
/// </summary>
public class OldRoadPlacer
{
    public static readonly BlockType Gravel = GD.Load<BlockType>("res://blocks/data/gravel.tres");
    /// <summary>How much of the road is left, from its middle to its edge.</summary>
    public const double CoverMiddle = 0.95;
    public const double CoverEdge = 0.5;
    /// <summary>Each cell looks for a neighbor in these directions only, so no road is drawn twice.</summary>
    private static readonly Vector2I[] NeighborCells = [
        new Vector2I(1, 0), new Vector2I(0, 1), new Vector2I(1, 1), new Vector2I(-1, 1),
        new Vector2I(2, 0), new Vector2I(0, 2), new Vector2I(2, 1), new Vector2I(1, 2), new Vector2I(-1, 2), new Vector2I(-2, 1),
    ];
    public const double MaxLength = 280.0;
    private const int Salt = 0x40ad;

    private int _seed;
    private LandmarkPlacer _landmarks;
    private readonly PlanCache<List<OldRoad>> _roadsAround;

    public OldRoadPlacer(int noiseSeed, LandmarkPlacer landmarks)
    {
        _roadsAround = new PlanCache<List<OldRoad>>(64, PlanRoadsAround);
        _seed = noiseSeed;
        _landmarks = landmarks;
    }

    public void AddRoadsTo(ColumnPlan plan)
    {
        Vector2 center = (Vector2)plan.Start + Vector2.One * ChunkData.ChunkSize / 2.0f;
        Vector2I cell = (Vector2I)(center / LandmarkPlacer.CellSize).Floor();
        foreach (OldRoad road in _roadsAround.GetPlan(cell))
        {
            if (road.IsNear(center, OldRoad.Bend + OldRoad.HalfWidth + ChunkData.ChunkSize))
            {
                plan.Roads.Add(road);
                WearGround(plan, road);
            }
        }
    }

    /// <summary>Every road that may cross the cell.</summary>
    private List<OldRoad> PlanRoadsAround(Vector2I cell)
    {
        List<OldRoad> roads = [];
        for (int cellZ = cell.Y - 2; cellZ < cell.Y + 3; cellZ++)
        {
            for (int cellX = cell.X - 2; cellX < cell.X + 3; cellX++)
            {
                AddRoadsFrom(new Vector2I(cellX, cellZ), roads);
            }
        }
        return roads;
    }

    private void AddRoadsFrom(Vector2I cell, List<OldRoad> roads)
    {
        LandmarkPlan from = _landmarks.GetSiteOrNull(cell);
        if (from == null || !from.Landmark.IsBuiltByPeople)
            return;
        foreach (Vector2I neighbor in NeighborCells)
        {
            LandmarkPlan to = _landmarks.GetSiteOrNull(cell + neighbor);
            if (to == null || !to.Landmark.IsBuiltByPeople)
                continue;
            OldRoad road = new(from, to);
            if (road.Length <= MaxLength)
            {
                roads.Add(road);
            }
        }
    }

    private void WearGround(ColumnPlan plan, OldRoad road)
    {
        for (int index = 0; index < plan.Heights.Length; index++)
        {
            if (plan.Heights[index] <= Terrain.WaterLevel + 1)
                continue;
            Vector2I block = plan.ToBlock(index);
            double fromMiddle = road.GetDistanceFromMiddle(block);
            if (fromMiddle < OldRoad.HalfWidth && Roll(block) < Mathf.Lerp(CoverMiddle, CoverEdge, fromMiddle / OldRoad.HalfWidth))
            {
                plan.RoadColumns[index] = true;
            }
        }
    }

    public static bool IsOnRoad(Vector2I block, List<OldRoad> roads) =>
        roads.Any(road => road.Covers(block));

    public void Draw(ChunkCanvas canvas, int chunkStartY, ColumnPlan plan)
    {
        foreach (int index in plan.RoadColumns.Keys)
        {
            int localY = plan.Heights[index] - 1 - chunkStartY;
            if (localY != Mathf.Clamp(localY, -ChunkData.PadSize, ChunkData.ChunkSize))
                continue;
            Vector2I column = ColumnPlan.ToLocal(index);
            canvas.ReplaceRock(new Vector3I(column.X, localY, column.Y), Gravel.Id);
        }
    }

    private double Roll(Vector2I block) =>
        HashRandom.GetFraction((uint)GD.Hash(new Vector4I(block.X, block.Y, _seed, Salt)));
}
