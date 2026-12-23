using System.Collections.Generic;
using System.Linq;
using System;
using Godot;

namespace VoxelTown;

/// <summary>At most one patch per CellSize² cell. It replaces the biome's own ground plants there.</summary>
public class ForagePlacer
{
    public const int CellSize = 24;
    private static readonly CellGrid Grid = new(CellSize);
    public const int MaxPatchRadius = 8;
    private const int Salt = 0xf0a6;

    private readonly IReadOnlyList<ForageKind> _kinds;

    private readonly int _seed;
    private readonly TerrainShape _shape;
    private readonly PlanCache<ForagePatch> _patches;

    public ForagePlacer(int noiseSeed, TerrainShape shape, IReadOnlyList<ForageKind> kinds)
    {
        _patches = new PlanCache<ForagePatch>(128, PlanPatch);
        _seed = noiseSeed;
        _shape = shape;
        _kinds = kinds;
    }

    /// <summary>Block id by column index (see ColumnGround).</summary>
    public Dictionary<int, int> PlanPlants(ColumnGround ground)
    {
        Dictionary<int, int> plants = [];
        Vector2I margin = Vector2I.One * (MaxPatchRadius + ChunkData.PadSize);
        Vector2I lastColumn = ground.Start + Vector2I.One * (ChunkData.ChunkSize - 1) + margin;
        foreach (Vector2I cell in Grid.GetCells(ground.Start - margin, lastColumn))
        {
            ForagePatch patch = _patches.GetPlan(cell);
            if (patch.Kind != null)
            {
                AddPatch(plants, ground, patch);
            }
        }
        return plants;
    }

    private void AddPatch(Dictionary<int, int> plants, ColumnGround ground, ForagePatch patch)
    {
        int radius = patch.Kind.PatchRadius;
        Vector2I first = (patch.Center - Vector2I.One * radius - ground.Start).Clamp(-ChunkData.PadSize, ChunkData.ChunkSize + ChunkData.PadSize);
        Vector2I last = (patch.Center + Vector2I.One * radius - ground.Start).Clamp(-ChunkData.PadSize - 1, ChunkData.ChunkSize);
        for (int localZ = first.Y; localZ < last.Y + 1; localZ++)
        {
            for (int localX = first.X; localX < last.X + 1; localX++)
            {
                Vector2I block = ground.Start + new Vector2I(localX, localZ);
                double fromCenter = (double)((Vector2)(block - patch.Center)).Length() / radius;
                double roll = HashRandom.GetFraction((uint)GD.Hash(new Vector4I(block.X, block.Y, _seed, Salt)));
                // Thins out slowly, then faster towards the edge. Negative, so nothing, in the corners.
                double densityHere = patch.Kind.Density * (1.0 - Math.Pow(fromCenter, 2));
                if (roll < densityHere)
                {
                    plants[ColumnGround.ToIndex(localX, localZ)] = patch.Kind.Block.Id;
                }
            }
        }
    }

    private ForagePatch PlanPatch(Vector2I cell)
    {
        SeededRandom rng = new((uint)GD.Hash(new Vector4I(cell.X, cell.Y, _seed, Salt)));
        Vector2I center = cell * CellSize + new Vector2I(rng.NextInt(0, CellSize - 1), rng.NextInt(0, CellSize - 1));
        string biomeName = _shape.GetBiome(center.X, center.Y).Name;
        double roll = rng.NextFraction();
        foreach (ForageKind kind in _kinds)
        {
            if (!kind.Biomes.Contains(biomeName))
                continue;
            roll -= kind.PatchChance;
            if (roll < 0.0)
                return new ForagePatch(kind, center);
        }
        return new ForagePatch(null, center);
    }
}
