using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>At most one landmark per CELL_SIZE² cell, on ground flat enough for it.</summary>
public class LandmarkPlacer
{
    public const int CellSize = 144;
    public const double LandmarkChance = 0.7;
    public const int SpotsTried = 6;
    /// <summary>Cells whose landmark must be on a river. They get more tries, because rivers are narrow.</summary>
    public const double RiverCellShare = 0.25;
    public const int RiverSpotsTried = 24;
    public const int MaxReach = 24;
    public const double MinBlocksToCenter = 70.0;
    private const int Salt = 0x1a4d;

    private int _seed;
    private TerrainShape _shape;
    private NodePlacer _nodes;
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

    /// <summary>
    /// Fills the plan's landmarks: those near enough to keep its trees away, and the blocks of those that
    /// reach into it.
    /// </summary>
    public void AddLandmarksTo(ColumnPlan plan)
    {
        int margin = MaxReach + TreePlacer.Reach;
        Vector2I firstCell = (Vector2I)((Vector2)(plan.Start - Vector2I.One * margin) / CellSize).Floor();
        Vector2I lastCell = (Vector2I)((Vector2)(plan.Start + Vector2I.One * (ChunkData.ChunkSize + margin)) / CellSize).Floor();
        for (int cellZ = firstCell.Y; cellZ < lastCell.Y + 1; cellZ++)
        {
            for (int cellX = firstCell.X; cellX < lastCell.X + 1; cellX++)
            {
                Vector2I cell = new Vector2I(cellX, cellZ);
                LandmarkPlan site = GetSiteOrNull(cell);
                if (site == null)
                    continue;
                Vector2I center = new Vector2I(site.Origin.X, site.Origin.Z);
                if (IsWithin(plan, center, site.Landmark.Reach + TreePlacer.Reach))
                {
                    plan.Landmarks.Add(site);
                }
                if (IsWithin(plan, center, site.Landmark.Reach))
                {
                    LandmarkPlan landmark = GetLandmarkOrNull(cell);
                    AddNodes(plan, landmark);
                    AddBlocks(plan, landmark);
                }
            }
        }
    }

    private void AddNodes(ColumnPlan plan, LandmarkPlan landmark)
    {
        foreach (Vector3I anchor in landmark.NodeAnchors)
        {
            RandomNumberGenerator rng = new();
            rng.Seed = (uint)GD.Hash(anchor);
            plan.LandmarkNodes.Add(_nodes.PlanRichNode(anchor, rng));
            plan.LowestNonStone = Mathf.Min(plan.LowestNonStone, anchor.Y);
        }
    }

    private void AddBlocks(ColumnPlan plan, LandmarkPlan landmark)
    {
        foreach (Vector3I block in landmark.Blocks.Keys)
        {
            if (IsWithin(plan, new Vector2I(block.X, block.Z), 0))
            {
                plan.LandmarkBlocks[block] = landmark.Blocks[block];
                plan.HighestLandmarkBlock = Mathf.Max(plan.HighestLandmarkBlock, block.Y);
                plan.LowestNonStone = Mathf.Min(plan.LowestNonStone, block.Y);
            }
        }
    }

    /// <summary>Whether the column is in the plan's chunk, padding included, or at most that many blocks away.</summary>
    private static bool IsWithin(ColumnPlan plan, Vector2I column, int distance)
    {
        Vector2I first = plan.Start - Vector2I.One * (ChunkData.PadSize + distance);
        Vector2I last = plan.Start + Vector2I.One * (ChunkData.ChunkSize + ChunkData.PadSize - 1 + distance);
        return column == column.Clamp(first, last);
    }

    public void Draw(ChunkCanvas canvas, Vector3I chunkStart, ColumnPlan plan)
    {
        foreach (Vector3I block in plan.LandmarkBlocks.Keys)
        {
            int localY = block.Y - chunkStart.Y;
            if (localY == Mathf.Clamp(localY, -ChunkData.PadSize, ChunkData.ChunkSize))
            {
                canvas.Replace(block - chunkStart, plan.LandmarkBlocks[block]);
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
        Vector2I firstCell = (Vector2I)((Vector2)(column - Vector2I.One * MaxReach) / CellSize).Floor();
        Vector2I lastCell = (Vector2I)((Vector2)(column + Vector2I.One * MaxReach) / CellSize).Floor();
        for (int cellZ = firstCell.Y; cellZ < lastCell.Y + 1; cellZ++)
        {
            for (int cellX = firstCell.X; cellX < lastCell.X + 1; cellX++)
            {
                LandmarkPlan site = GetSiteOrNull(new Vector2I(cellX, cellZ));
                if (site != null && site.IsNear(column))
                    return site;
            }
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
        RandomNumberGenerator rng = new();
        rng.Seed = (uint)GD.Hash(site.Origin);
        site.Landmark.Draw(plan, rng, _shape);
        return plan;
    }

    private LandmarkPlan PlanSite(Vector2I cell)
    {
        RandomNumberGenerator rng = new();
        rng.Seed = (uint)GD.Hash(new Vector4I(cell.X, cell.Y, _seed, Salt));
        LandmarkPlan nothing = new(null, Vector3I.Zero);
        if (rng.Randf() >= LandmarkChance)
            return nothing;
        bool isRiverCell = rng.Randf() < RiverCellShare;
        for (int spotIndex = 0; spotIndex < (isRiverCell ? RiverSpotsTried : SpotsTried); spotIndex++)
        {
            Vector2I column = cell * CellSize + new Vector2I(rng.RandiRange(0, CellSize - 1), rng.RandiRange(0, CellSize - 1));
            int ground = _shape.GetSurfaceHeight(column.X, column.Y);
            if (isRiverCell != (ground < Terrain.WaterLevel))
                continue;
            Landmark landmark = PickLandmarkOrNull(_shape.GetBiome(column.X, column.Y).Name, isRiverCell, rng.Randf());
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
