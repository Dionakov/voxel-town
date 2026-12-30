using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>The raccoons that are out tonight.</summary>
public partial class Raccoons : Node3D
{
    /// <summary>The limit for all of them together. Exploring this many cells takes about 0.5 ms.</summary>
    private const int CellsExploredPerTick = 50;
    /// <summary>How far from the center of the town they appear, in blocks.</summary>
    private const int MinDistance = 45;
    private const int MaxDistance = 60;
    /// <summary>They never appear closer to the player than this, in blocks.</summary>
    private const float MinDistanceToPlayer = 32.0f;
    /// <summary>How far to the left and to the right of the side they come from.</summary>
    private const int MaxSideways = 15;
    private const int MaxHeightDifference = 24;
    private const int MaxTries = 30;
    /// <summary>How far apart they appear.</summary>
    private const int GroupRadius = 3;

    private readonly IBlockSpace _blocks;
    private readonly Chests _chests;
    private readonly Func<IEnumerable<IFighter>> _listPeople;
    private readonly SeededRandom _random;
    private readonly WalkGrid _grid;
    private readonly Pathfinder _pathfinder;
    private readonly List<Raccoon> _raccoons = [];
    private readonly Dictionary<ItemDefinition, int> _stolen = [];

    /// <param name="listPeople">The people whom they can attack.</param>
    public Raccoons(IBlockSpace blocks, Chests chests, Func<IEnumerable<IFighter>> listPeople, SeededRandom random)
    {
        _blocks = blocks;
        _chests = chests;
        _listPeople = listPeople;
        _random = random;
        _grid = WalkGrid.Over(blocks, canOpenDoors: false);
        _pathfinder = new Pathfinder(_grid);
    }

    /// <summary>Raised when the last one is gone, with what they took all together.</summary>
    public event Action<IReadOnlyDictionary<ItemDefinition, int>>? AllLeft;

    public IReadOnlyList<Raccoon> All => _raccoons;

    /// <summary>Finds a place out of sight on that side of the town. Null if there is none, or if the land isn't loaded.</summary>
    public Vector3I? FindDen(Vector3I townCenter, Vector3I side, Vector3 playerPosition)
    {
        Vector3I sideways = new(side.Z, 0, side.X);
        for (int tries = 0; tries < MaxTries; tries++)
        {
            Vector3I column = townCenter + side * _random.NextInt(MinDistance, MaxDistance) + sideways * _random.NextInt(-MaxSideways, MaxSideways);
            if (FindGround(column) is Vector3I den && playerPosition.DistanceTo(den) >= MinDistanceToPlayer)
                return den;
        }
        return null;
    }

    public void Send(Vector3I den, int count)
    {
        // The raccoon of the first nights, which comes alone, never attacks anybody.
        HashSet<Vector3I> targets = [];
        Func<IEnumerable<IFighter>> listPrey = count > 1 ? _listPeople : () => [];
        for (int index = 0; index < count; index++)
        {
            Vector3I offset = new(_random.NextInt(-GroupRadius, GroupRadius), 0, _random.NextInt(-GroupRadius, GroupRadius));
            Raccoon raccoon = new(_grid, _pathfinder, _chests, FindGround(den + offset) ?? den, targets, listPrey);
            _raccoons.Add(raccoon);
            AddChild(raccoon);
        }
    }

    /// <summary>The raccoon on that line that is nearest to its start and can be fought. Null if there is none.</summary>
    public Raccoon? FindOnLine(Vector3 start, Vector3 end) => _raccoons
        .Where(raccoon => raccoon.IsThreat && raccoon.IsBetween(start, end))
        .MinBy(raccoon => raccoon.Position.DistanceSquaredTo(start));

    /// <summary>Makes them all disappear, with what they carry.</summary>
    public void SendAway()
    {
        foreach (Raccoon raccoon in _raccoons.ToList())
        {
            Remove(raccoon);
        }
        Finish();
    }

    public override void _PhysicsProcess(double delta) => Tick(delta);

    public void Tick(double delta)
    {
        if (_raccoons.Count == 0)
            return;
        FindPaths();
        foreach (Raccoon raccoon in _raccoons.ToList())
        {
            // In a chunk that isn't loaded, it would fall.
            if (_blocks.IsLoaded(raccoon.Cell))
            {
                raccoon.Tick(delta);
            }
            if (raccoon.IsGone || !_blocks.IsLoaded(raccoon.Cell))
            {
                Remove(raccoon);
            }
        }
        if (_raccoons.Count == 0)
        {
            Finish();
        }
    }

    private void Finish()
    {
        AllLeft?.Invoke(_stolen.ToDictionary());
        _stolen.Clear();
    }

    private void FindPaths()
    {
        int cellsLeft = CellsExploredPerTick;
        foreach (Raccoon raccoon in _raccoons.Where(raccoon => raccoon.NeedsPath))
        {
            cellsLeft -= raccoon.FindPath(cellsLeft);
            if (cellsLeft <= 0)
                return;
        }
    }

    private void Remove(Raccoon raccoon)
    {
        _raccoons.Remove(raccoon);
        raccoon.QueueFree();
        if (raccoon.Loot is ItemStack loot)
        {
            _stolen[loot.Item] = _stolen.GetValueOrDefault(loot.Item) + loot.Count;
        }
    }

    /// <summary>The highest dry cell of that column where one can stand, but not in a tree.</summary>
    private Vector3I? FindGround(Vector3I column)
    {
        for (int height = MaxHeightDifference; height >= -MaxHeightDifference; height--)
        {
            Vector3I cell = column + height * Vector3I.Up;
            if (!_blocks.IsLoaded(cell))
                return null;
            if (_grid.CanStand(cell) && !_grid.IsWater(cell) && !BlockRegistry.GetType(_blocks.GetBlock(cell + Vector3I.Down)).IsTreePart)
                return cell;
        }
        return null;
    }
}
