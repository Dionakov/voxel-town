using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Times a crowd of villagers on generated terrain, without drawing them. Build the game first, then:
/// godot --headless --path . -s res://dev/benchmarks/VillagerBenchmark.cs
/// </summary>
public partial class VillagerBenchmark : SceneTree
{
    private const int Seed = 3293283;
    private const int VillagerCount = 30;
    private const int ChunkRadius = 5;
    private const int OrderDistance = 48;
    private const double Tick = 1.0 / 60.0;
    private const int WarmUpTicks = 1200;

    private readonly ChunkMap _map = new();
    private TerrainGenerator _generator = null!;
    private WalkGrid _grid = null!;

    public override void _Initialize()
    {
        _generator = new TerrainGenerator(Seed, WorldContent.Load());
        LoadChunks();
        _grid = new WalkGrid(
            cell => BlockRegistry.GetType(_map.GetBlock(cell)).IsSolid,
            cell => _map.GetBlock(cell) == BlockId.Water,
            block => BlockRegistry.GetType(_map.GetBlock(block)).WalkSpeedRatio);
        Pathfinder pathfinder = new(_grid);

        Villagers villagers = new() { VillagerScene = GD.Load<PackedScene>("res://villagers/villager.tscn") };
        villagers.Setup(_grid, _map.IsLoaded, VillagerSkins.Load(), Traits.Load(), ItemCatalog.Load());
        for (int index = 0; index < VillagerCount; index++)
        {
            villagers.Add(FindGround(index % 6 * 3, index / 6 * 3));
        }
        TimeTicks(villagers, WarmUpTicks);
        Report("strolling", TimeTicks(villagers, 3600));
        villagers.SendAllTo(FindGround(OrderDistance, 0));
        Report($"sent {OrderDistance} blocks away", TimeTicks(villagers, 1200));
        Vector3I unreachable = FindGround(OrderDistance, 0) + 20 * Vector3I.Up;
        _map.SetBlock(unreachable + Vector3I.Down, BlockId.Stone);
        Vector3I start = FindGround(0, 0);
        Report("one search without a way", Enumerable.Range(0, 30).Select(_ => MeasureMs(() => pathfinder.FindPath(start, unreachable))).ToList());
        villagers.SendAllTo(unreachable);
        Report("sent where there is no way", TimeTicks(villagers, 1200));
        villagers.Free();
        Quit();
    }

    private void LoadChunks()
    {
        for (int x = -ChunkRadius; x <= ChunkRadius; x++)
        {
            for (int y = 0; y < World.WorldHeight; y++)
            {
                for (int z = -ChunkRadius; z <= ChunkRadius; z++)
                {
                    Vector3I position = new(x, y, z);
                    _map.Add(position).Loaded(_generator.Generate(position), null);
                }
            }
        }
    }

    /// <summary>
    /// The place to stand that is nearest to the surface of the terrain. Trees and landmarks can
    /// cover the surface or dig into it.
    /// </summary>
    private Vector3I FindGround(int x, int z)
    {
        int surface = _generator.GetSurfaceHeight(x, z) + 1;
        return Enumerable.Range(0, World.WorldHeight * ChunkData.ChunkSize)
            .OrderBy(y => Mathf.Abs(y - surface))
            .Select(y => new Vector3I(x, y, z))
            .First(_grid.CanStand);
    }

    private static List<double> TimeTicks(Villagers villagers, int count) =>
        Enumerable.Range(0, count)
            .Select(_ => MeasureMs(() => villagers.Tick(Tick)))
            .ToList();

    private static double MeasureMs(Action action)
    {
        ulong start = Time.GetTicksUsec();
        action();
        return (Time.GetTicksUsec() - start) / 1000.0;
    }

    private static void Report(string name, List<double> ticksMs)
    {
        List<double> sorted = [.. ticksMs.Order()];
        GD.Print($"VILLAGERS {name}: average {sorted.Average():F3} ms, 99% under {sorted[(int)(sorted.Count * 0.99)]:F2}, worst {sorted[^1]:F2}");
    }
}
