using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>At most one landmark per CELL_SIZE² cell, on ground flat enough for it.</summary>
public class LandmarkPlacer
{
    public const int CellSize = 144;
    public static readonly CellGrid Grid = new(CellSize);
    public const double LandmarkChance = 0.7;
    public const int SpotsTried = 6;
    /// <summary>Cells whose landmark must be on a river. They get more tries, because rivers are narrow.</summary>
    public const double RiverCellShare = 0.25;
    public const int RiverSpotsTried = 24;
    public const int MaxReach = 24;
    public const double MinBlocksToCenter = 70.0;
    private const int Salt = 0x1a4d;

    private readonly int _seed;
    private readonly TerrainShape _shape;
    private readonly NodePlacer _nodes;
    private readonly IReadOnlyList<Landmark> _landmarks;
    /// <summary>Where each landmark stands, without its blocks: cheap, for whoever needs many cells.</summary>
    private readonly PlanCache<LandmarkPlan> _sites;
    private readonly PlanCache<LandmarkPlan> _plans;

    public LandmarkPlacer(int noiseSeed, TerrainShape shape, NodePlacer nodes, IReadOnlyList<Landmark> landmarks)
    {
        _sites = new PlanCache<LandmarkPlan>(512, PlanSite);
        _plans = new PlanCache<LandmarkPlan>(64, PlanLandmark);
        _seed = noiseSeed;
        _shape = shape;
        _nodes = nodes;
        _landmarks = landmarks;
    }

    /// <summary>The landmarks near enough to keep the trees of this ground away.</summary>
    public List<LandmarkPlan> FindSitesNear(ColumnGround ground) =>
        FindSitesWithin(ground, TreePlacer.Reach).ToList();

    /// <summary>What the landmarks around put on this ground.</summary>
    public LandmarkPieces PlanPieces(ColumnGround ground)
    {
        List<LandmarkPlan> landmarks = FindSitesWithin(ground, 0)
            .Select(site => GetLandmarkOrNull(Grid.GetCell(site.Column)))
            .ToList();
        Dictionary<Vector3I, int> blocks = [];
        foreach ((Vector3I block, int blockId) in landmarks.SelectMany(landmark => landmark.Blocks))
        {
            if (ground.IsWithin(0, new Vector2I(block.X, block.Z)))
            {
                blocks[block] = blockId;
            }
        }
        List<NodePlan> nodes = landmarks.SelectMany(landmark => landmark.NodeAnchors)
            .Select(anchor => _nodes.PlanRichNode(anchor, new SeededRandom((uint)GD.Hash(anchor))))
            .ToList();
        return new LandmarkPieces(blocks, nodes);
    }

    /// <summary>The landmarks whose blocks come at most that many blocks away from the ground.</summary>
    private IEnumerable<LandmarkPlan> FindSitesWithin(ColumnGround ground, int distance)
    {
        Vector2I margin = Vector2I.One * (MaxReach + ChunkData.PadSize + distance);
        Vector2I lastColumn = ground.Start + Vector2I.One * (ChunkData.ChunkSize - 1) + margin;
        return Grid.GetCells(ground.Start - margin, lastColumn)
            .Select(GetSiteOrNull)
            .Where(site => site != null && ground.IsWithin(site.Landmark.Reach + distance, site.Column));
    }

    public void Draw(ChunkCanvas canvas, Vector3I chunkStart, LandmarkPieces pieces)
    {
        foreach ((Vector3I block, int blockId) in pieces.Blocks)
        {
            Vector3I local = block - chunkStart;
            if (!ChunkData.AreCoordsOutOfBounds(local))
            {
                canvas.Replace(local, blockId);
            }
        }
    }

    /// <summary>The caches can't hold null, so a cell without a landmark has a plan whose landmark is null.</summary>
    public LandmarkPlan GetLandmarkOrNull(Vector2I cell)
    {
        if (GetSiteOrNull(cell) == null)
            return null;
        return _plans.GetPlan(cell);
    }

    /// <summary>Null when no landmark covers the column.</summary>
    public LandmarkPlan FindAt(Vector2I column)
    {
        Vector2I margin = Vector2I.One * MaxReach;
        foreach (Vector2I cell in Grid.GetCells(column - margin, column + margin))
        {
            LandmarkPlan site = GetSiteOrNull(cell);
            if (site != null && site.IsNear(column))
                return site;
        }
        return null;
    }

    public LandmarkPlan GetSiteOrNull(Vector2I cell)
    {
        LandmarkPlan site = _sites.GetPlan(cell);
        return site.Landmark != null ? site : null;
    }

    private LandmarkPlan PlanLandmark(Vector2I cell)
    {
        LandmarkPlan site = GetSiteOrNull(cell);
        LandmarkPlan plan = new(site.Landmark, site.Origin);
        SeededRandom rng = new((uint)GD.Hash(site.Origin));
        site.Landmark.Draw(plan, rng, _shape);
        return plan;
    }

    private LandmarkPlan PlanSite(Vector2I cell)
    {
        SeededRandom rng = new((uint)GD.Hash(new Vector4I(cell.X, cell.Y, _seed, Salt)));
        LandmarkPlan nothing = new(null, Vector3I.Zero);
        if (rng.NextFraction() >= LandmarkChance)
            return nothing;
        bool isRiverCell = rng.NextFraction() < RiverCellShare;
        for (int spotIndex = 0; spotIndex < (isRiverCell ? RiverSpotsTried : SpotsTried); spotIndex++)
        {
            Vector2I column = cell * CellSize + new Vector2I(rng.NextInt(0, CellSize - 1), rng.NextInt(0, CellSize - 1));
            int ground = _shape.GetSurfaceHeight(column.X, column.Y);
            if (isRiverCell != (ground < Terrain.WaterLevel))
                continue;
            Landmark landmark = PickLandmarkOrNull(_shape.GetBiome(column.X, column.Y).Name, isRiverCell, rng.NextFraction());
            if (landmark == null)
                continue;
            // In its own cell, or chunks far from the cell would miss it.
            column = landmark.FindCenter(column, _shape).Clamp(cell * CellSize, (cell + Vector2I.One) * CellSize - Vector2I.One);
            ground = _shape.GetSurfaceHeight(column.X, column.Y);
            if (((Vector2)column).Length() < MinBlocksToCenter || !Fits(landmark, column))
                continue;
            return new LandmarkPlan(landmark, new Vector3I(column.X, ground, column.Y));
        }
        return nothing;
    }

    private Landmark PickLandmarkOrNull(string biomeName, bool isInWater, double roll)
    {
        List<Landmark> fitting = _landmarks.Where(landmark => landmark.StandsInWater() == isInWater && landmark.Biomes.Contains(biomeName)).ToList();
        if (fitting.Count == 0)
            return null;
        float[] weights = fitting.Select(landmark => (float)landmark.Weight).ToArray();
        return fitting[NodePlacer.PickWeightedIndex(weights, roll)];
    }

    private bool Fits(Landmark landmark, Vector2I column) =>
        landmark.Fits(column, _shape) && _nodes.PlanNodesNearChunk(column, landmark.Reach + NodeFootprint.Size.X).Count == 0;
}
