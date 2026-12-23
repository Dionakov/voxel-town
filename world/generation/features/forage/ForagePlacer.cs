using System.Collections.Generic;
using System.Linq;
using System;
using Godot;

namespace VoxelTown;

/// <summary>At most one patch per CELL_SIZE² cell. It replaces the biome's own ground plants there.</summary>
public class ForagePlacer
{
    public const int CellSize = 24;
    public const int MaxPatchRadius = 8;
    public const string KindsDir = "res://world/generation/features/forage/data";
    private const int Salt = 0xf0a6;

    public class Patch
    {
        public ForageKind Kind { get; set; }
        public Vector2I Center { get; set; }
    }

    public static List<ForageKind> Kinds { get; set; } = [];

    private int _seed;
    private TerrainShape _shape;
    private readonly PlanCache<ForagePlacer.Patch> _patches;

    static ForagePlacer()
    {
        List<string> files = ResourceLoader.ListDirectory(KindsDir).Where(file => file.EndsWith(".tres")).ToList();
        files.Sort();
        Kinds = files.Select(file => GD.Load<ForageKind>(KindsDir.PathJoin(file))).ToList();
    }

    public ForagePlacer(int noiseSeed, TerrainShape shape)
    {
        _patches = new PlanCache<ForagePlacer.Patch>(128, PlanPatch);
        _seed = noiseSeed;
        _shape = shape;
    }

    /// <summary>Block id by column index (see ColumnPlan), added to plan.ground_plants.</summary>
    public void AddPatchesTo(ColumnPlan plan)
    {
        Vector2I margin = Vector2I.One * (MaxPatchRadius + ChunkData.PadSize);
        Vector2I firstCell = (Vector2I)((Vector2)(plan.Start - margin) / CellSize).Floor();
        Vector2I lastCell = (Vector2I)((Vector2)(plan.Start + Vector2I.One * ChunkData.ChunkSize + margin) / CellSize).Floor();
        for (int cellZ = firstCell.Y; cellZ < lastCell.Y + 1; cellZ++)
        {
            for (int cellX = firstCell.X; cellX < lastCell.X + 1; cellX++)
            {
                ForagePlacer.Patch patch = _patches.GetPlan(new Vector2I(cellX, cellZ));
                if (patch.Kind != null)
                {
                    AddPatch(plan, patch);
                }
            }
        }
    }

    private void AddPatch(ColumnPlan plan, ForagePlacer.Patch patch)
    {
        int radius = patch.Kind.PatchRadius;
        Vector2I first = (patch.Center - Vector2I.One * radius - plan.Start).Clamp(-ChunkData.PadSize, ChunkData.ChunkSize + ChunkData.PadSize);
        Vector2I last = (patch.Center + Vector2I.One * radius - plan.Start).Clamp(-ChunkData.PadSize - 1, ChunkData.ChunkSize);
        for (int localZ = first.Y; localZ < last.Y + 1; localZ++)
        {
            for (int localX = first.X; localX < last.X + 1; localX++)
            {
                Vector2I block = plan.Start + new Vector2I(localX, localZ);
                double fromCenter = (double)((Vector2)(block - patch.Center)).Length() / radius;
                double roll = HashRandom.GetFraction((uint)GD.Hash(new Vector4I(block.X, block.Y, _seed, Salt)));
                // Thins out slowly, then faster towards the edge. Negative, so nothing, in the corners.
                double densityHere = patch.Kind.Density * (1.0 - Math.Pow(fromCenter, 2));
                if (roll < densityHere)
                {
                    plan.GroundPlants[ColumnPlan.ToIndex(localX, localZ)] = patch.Kind.Block.Id;
                }
            }
        }
    }

    private ForagePlacer.Patch PlanPatch(Vector2I cell)
    {
        RandomNumberGenerator rng = new();
        rng.Seed = (uint)GD.Hash(new Vector4I(cell.X, cell.Y, _seed, Salt));
        ForagePlacer.Patch patch = new();
        patch.Center = cell * CellSize + new Vector2I(rng.RandiRange(0, CellSize - 1), rng.RandiRange(0, CellSize - 1));
        string biomeName = _shape.GetBiome(patch.Center.X, patch.Center.Y).Name;
        double roll = rng.Randf();
        foreach (ForageKind kind in Kinds)
        {
            if (!kind.Biomes.Contains(biomeName))
                continue;
            roll -= kind.PatchChance;
            if (roll < 0.0)
            {
                patch.Kind = kind;
                break;
            }
        }
        return patch;
    }
}
