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
    public const double HalfWidth = 1.7;
    /// <summary>How much of the road is left, from its middle to its edge.</summary>
    public const double CoverMiddle = 0.95;
    public const double CoverEdge = 0.5;
    /// <summary>How far a road strays from the straight line, and over how many blocks.</summary>
    public const double Bend = 14.0;
    public const double BendLength = 90.0;
    /// <summary>Each cell looks for a neighbor in these directions only, so no road is drawn twice.</summary>
    private static readonly Vector2I[] NeighborCells = [
        new Vector2I(1, 0), new Vector2I(0, 1), new Vector2I(1, 1), new Vector2I(-1, 1),
        new Vector2I(2, 0), new Vector2I(0, 2), new Vector2I(2, 1), new Vector2I(1, 2), new Vector2I(-1, 2), new Vector2I(-2, 1),
    ];
    public const double MaxLength = 280.0;
    private const int Salt = 0x40ad;

    public class Road
    {
        public Vector2 Start { get; set; }
        public Vector2 Direction { get; set; }
        public double Length { get; set; }
        public double BendSide { get; set; }
        /// <summary>The road begins and ends outside the landmarks.</summary>
        public double StartGap { get; set; }
        public double EndGap { get; set; }

        public Road(LandmarkPlan from, LandmarkPlan to)
        {
            Start = new Vector2(from.Origin.X, from.Origin.Z);
            Vector2 offset = new Vector2(to.Origin.X, to.Origin.Z) - Start;
            Length = offset.Length();
            Direction = offset / (float)Length;
            BendSide = ((uint)GD.Hash((Vector2I)Start) & 1) != 0 ? 1.0 : -1.0;
            StartGap = from.Landmark.Reach;
            EndGap = to.Landmark.Reach;
        }

        /// <summary>INF past its ends.</summary>
        public double GetDistanceFromMiddle(Vector2I block)
        {
            Vector2 offset = (Vector2)block - Start;
            double along = offset.Dot(Direction);
            if (along < StartGap || along > Length - EndGap)
                return double.PositiveInfinity;
            // Both ends stay in place: the bend grows from 0 and shrinks back to 0.
            double bend = Mathf.Sin(along / OldRoadPlacer.BendLength * Math.Tau) * BendSide * OldRoadPlacer.Bend * Mathf.Sin(along / Length * Math.PI);
            return Mathf.Abs(offset.Cross(Direction) - bend);
        }

        public bool IsNear(Vector2 point, double distance) =>
            Geometry2D.GetClosestPointToSegment(point, Start, Start + Direction * (float)Length).DistanceTo(point) < distance;
    }

    public class CellRoads
    {
        public List<OldRoadPlacer.Road> Roads { get; set; } = [];
    }

    private int _seed;
    private LandmarkPlacer _landmarks;
    private readonly PlanCache<OldRoadPlacer.CellRoads> _roadsAround;

    public OldRoadPlacer(int noiseSeed, LandmarkPlacer landmarks)
    {
        _roadsAround = new PlanCache<OldRoadPlacer.CellRoads>(64, PlanRoadsAround);
        _seed = noiseSeed;
        _landmarks = landmarks;
    }

    public void AddRoadsTo(ColumnPlan plan)
    {
        Vector2 center = (Vector2)plan.Start + Vector2.One * ChunkData.ChunkSize / 2.0f;
        Vector2I cell = (Vector2I)(center / LandmarkPlacer.CellSize).Floor();
        OldRoadPlacer.CellRoads around = _roadsAround.GetPlan(cell);
        foreach (OldRoadPlacer.Road road in around.Roads)
        {
            if (road.IsNear(center, Bend + HalfWidth + ChunkData.ChunkSize))
            {
                plan.Roads.Add(road);
                WearGround(plan, road);
            }
        }
    }

    /// <summary>Every road that may cross the cell.</summary>
    private OldRoadPlacer.CellRoads PlanRoadsAround(Vector2I cell)
    {
        OldRoadPlacer.CellRoads around = new();
        for (int cellZ = cell.Y - 2; cellZ < cell.Y + 3; cellZ++)
        {
            for (int cellX = cell.X - 2; cellX < cell.X + 3; cellX++)
            {
                AddRoadsFrom(new Vector2I(cellX, cellZ), around.Roads);
            }
        }
        return around;
    }

    private void AddRoadsFrom(Vector2I cell, List<OldRoadPlacer.Road> roads)
    {
        LandmarkPlan from = _landmarks.GetSiteOrNull(cell);
        if (from == null || !from.Landmark.IsBuiltByPeople)
            return;
        foreach (Vector2I neighbor in NeighborCells)
        {
            LandmarkPlan to = _landmarks.GetSiteOrNull(cell + neighbor);
            if (to == null || !to.Landmark.IsBuiltByPeople)
                continue;
            OldRoadPlacer.Road road = new(from, to);
            if (road.Length <= MaxLength)
            {
                roads.Add(road);
            }
        }
    }

    private void WearGround(ColumnPlan plan, OldRoadPlacer.Road road)
    {
        for (int index = 0; index < plan.Heights.Length; index++)
        {
            if (plan.Heights[index] <= Terrain.WaterLevel + 1)
                continue;
            Vector2I block = plan.ToBlock(index);
            double fromMiddle = road.GetDistanceFromMiddle(block);
            if (fromMiddle < HalfWidth && Roll(block) < Mathf.Lerp(CoverMiddle, CoverEdge, fromMiddle / HalfWidth))
            {
                plan.RoadColumns[index] = true;
            }
        }
    }

    public static bool IsOnRoad(Vector2I block, List<OldRoadPlacer.Road> roads) =>
        roads.Any(road => road.GetDistanceFromMiddle(block) < HalfWidth);

    public void Draw(ChunkCanvas canvas, int chunkStartY, ColumnPlan plan)
    {
        foreach (int index in plan.RoadColumns.Keys)
        {
            int localY = plan.Heights[index] - 1 - chunkStartY;
            if (localY != Mathf.Clamp(localY, -ChunkData.PadSize, ChunkData.ChunkSize))
                continue;
            Vector2I column = ColumnPlan.ToLocal(index);
            canvas.ReplaceRock(new Vector3I(column.X, localY, column.Y), Gravel.GetId());
        }
    }

    private double Roll(Vector2I block) =>
        HashRandom.GetFraction((uint)GD.Hash(new Vector4I(block.X, block.Y, _seed, Salt)));
}
