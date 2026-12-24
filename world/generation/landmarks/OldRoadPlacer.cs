using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Plans worn gravel roads between the places that people built, so that finding one leads the player to the
/// next. The roads stop at the water, because the bridges are gone.
/// </summary>
public class OldRoadPlacer
{
    public static readonly BlockType Gravel = GD.Load<BlockType>("res://blocks/data/gravel.tres");
    /// <summary>The share of the road's blocks that is left, in the middle and at the edge.</summary>
    public const double CoverMiddle = 0.95;
    public const double CoverEdge = 0.5;
    /// <summary>Each cell only connects to its neighbors in these directions, so that no road is drawn twice.</summary>
    private static readonly Vector2I[] NeighborCells = [
        new Vector2I(1, 0), new Vector2I(0, 1), new Vector2I(1, 1), new Vector2I(-1, 1),
        new Vector2I(2, 0), new Vector2I(0, 2), new Vector2I(2, 1), new Vector2I(1, 2), new Vector2I(-1, 2), new Vector2I(-2, 1),
    ];
    public const double MaxLength = 280.0;
    private const int Salt = 0x40ad;

    private readonly int _seed;
    private readonly LandmarkPlacer _landmarks;
    private readonly PlanCache<List<OldRoad>> _roadsAround;

    public OldRoadPlacer(int noiseSeed, LandmarkPlacer landmarks)
    {
        _roadsAround = new PlanCache<List<OldRoad>>(64, PlanRoadsAround);
        _seed = noiseSeed;
        _landmarks = landmarks;
    }

    public IReadOnlyList<OldRoad> FindRoadsNear(Vector2I chunkCorner)
    {
        Vector2 center = (Vector2)chunkCorner + Vector2.One * ChunkData.ChunkSize / 2.0f;
        return _roadsAround.GetPlan(LandmarkPlacer.Grid.GetCell((Vector2I)center))
            .Where(road => road.IsNear(center, OldRoad.Bend + OldRoad.HalfWidth + ChunkData.ChunkSize))
            .ToList();
    }

    /// <summary>The indices of the columns whose surface is gravel.</summary>
    public IReadOnlySet<int> PlanGravel(ColumnGround ground, IReadOnlyList<OldRoad> roads) =>
        Enumerable.Range(0, ColumnGround.ColumnCount)
            .Where(index => ground.Heights[index] > Terrain.WaterLevel + 1)
            .Where(index => roads.Any(road => IsGravelLeft(road, ground.ToBlock(index))))
            .ToHashSet();

    private bool IsGravelLeft(OldRoad road, Vector2I block)
    {
        double fromMiddle = road.GetDistanceFromMiddle(block);
        return fromMiddle < OldRoad.HalfWidth
            && Roll(block) < Mathf.Lerp(CoverMiddle, CoverEdge, fromMiddle / OldRoad.HalfWidth);
    }

    /// <summary>Every road that may cross the cell.</summary>
    private List<OldRoad> PlanRoadsAround(Vector2I cell) =>
        (from z in Enumerable.Range(cell.Y - 2, 5)
         from x in Enumerable.Range(cell.X - 2, 5)
         from road in PlanRoadsFrom(new Vector2I(x, z))
         select road).ToList();

    private IEnumerable<OldRoad> PlanRoadsFrom(Vector2I cell)
    {
        LandmarkPlan? from = GetBuiltSiteOrNull(cell);
        if (from == null)
            return [];
        return NeighborCells.Select(neighbor => GetBuiltSiteOrNull(cell + neighbor))
            .OfType<LandmarkPlan>()
            .Select(to => new OldRoad(from, to))
            .Where(road => road.Length <= MaxLength);
    }

    private LandmarkPlan? GetBuiltSiteOrNull(Vector2I cell)
    {
        LandmarkPlan? site = _landmarks.GetSiteOrNull(cell);
        return site != null && site.Landmark.IsBuiltByPeople ? site : null;
    }

    public void Draw(ChunkCanvas canvas, int chunkStartY, ColumnGround ground, IReadOnlySet<int> gravelColumns)
    {
        foreach (int index in gravelColumns)
        {
            int localY = ground.Heights[index] - 1 - chunkStartY;
            if (localY != Mathf.Clamp(localY, -ChunkData.PadSize, ChunkData.ChunkSize))
                continue;
            Vector2I column = ColumnGround.ToLocal(index);
            canvas.ReplaceRock(new Vector3I(column.X, localY, column.Y), Gravel.Id);
        }
    }

    private double Roll(Vector2I block) =>
        HashRandom.GetFraction((uint)GD.Hash(new Vector4I(block.X, block.Y, _seed, Salt)));
}
