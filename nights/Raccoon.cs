using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// A raccoon that comes at night. It takes an armful of goods from a chest that it can reach, and
/// runs back to where it came from.
/// </summary>
public partial class Raccoon : Node3D
{
    /// <summary>The most items that one raccoon takes. It never comes back for more.</summary>
    public const int Armful = 8;
    private const double SecondsToSteal = 2.0;
    /// <summary>How long it looks for something to steal before it gives up.</summary>
    private const double SecondsInTown = 300.0;
    /// <summary>How many chests it tries. The number is small because a search that finds no path is slow.</summary>
    private const int MaxChests = 8;
    private const double SpeedWithLoot = 0.8;

    private readonly Walker _walker;
    private readonly WalkGrid _grid;
    private readonly Chests _chests;
    private readonly Vector3I _den;
    private readonly RaccoonLook _look = new();
    private readonly HashSet<Vector3I> _triedChests = [];
    private double _secondsLeft = SecondsInTown;
    private double _secondsStealing;
    private Vector3I? _chest;
    /// <summary>The cell beside the chest, where it steals.</summary>
    private Vector3I _chestSide;
    private bool _isLeaving;

    /// <param name="grid">The cells where it can walk. It can't open doors.</param>
    /// <param name="den">Where it appears, and disappears again.</param>
    public Raccoon(WalkGrid grid, Pathfinder pathfinder, Chests chests, Vector3I den)
    {
        _walker = new Walker(grid, pathfinder, new WalkerSpeeds { Walk = 3.5 }, den, walkedDistanceTotal: 0.0);
        _grid = grid;
        _chests = chests;
        _den = den;
        Position = _walker.Position;
        AddChild(_look);
    }

    /// <summary>Whether it is back where it came from.</summary>
    public bool IsGone { get; private set; }
    /// <summary>What it stole. Null if it has nothing.</summary>
    public ItemStack? Loot { get; private set; }
    public Vector3I Cell => _walker.Cell;
    public bool NeedsPath => _walker.NeedsPath;

    /// <inheritdoc cref="Walker.FindPath"/>
    public int FindPath(int maxCells) => _walker.FindPath(maxCells);

    public void Tick(double delta)
    {
        _secondsLeft -= delta;
        if (_secondsLeft <= 0.0 && !_isLeaving)
        {
            Leave();
        }
        bool isStealing = false;
        if (_walker.Destination == null)
        {
            if (_isLeaving)
            {
                IsGone = true;
                return;
            }
            isStealing = _chest != null && Cell == _chestSide;
            if (isStealing)
            {
                Steal(delta);
            }
            else
            {
                GoToNextChest();
            }
        }
        Vector3 previousPosition = _walker.Position;
        _walker.Tick(delta);
        Position = _walker.Position;
        Show(isStealing, _walker.Position - previousPosition, delta);
    }

    private void GoToNextChest()
    {
        _chest = _triedChests.Count < MaxChests ? _chests.FindNearest(Cell, (position, chest) => !chest.IsEmpty && !_triedChests.Contains(position)) : null;
        if (_chest is not Vector3I next)
        {
            Leave();
            return;
        }
        _triedChests.Add(next);
        _secondsStealing = 0.0;
        if (_grid.ListCellsAround([next], Cell) is { Count: > 0 } sides)
        {
            _chestSide = sides[0];
            _walker.GoTo(_chestSide);
        }
    }

    private void Steal(double delta)
    {
        _secondsStealing += delta;
        if (_secondsStealing < SecondsToSteal)
            return;
        // It takes what there is most of, because the town misses it least.
        if (_chests.Find(_chest!.Value) is Chest { IsEmpty: false } chest)
        {
            ItemDefinition item = chest.Counts.MaxBy(entry => entry.Value).Key;
            Loot = new ItemStack(item, chest.Take(item, Math.Min(Armful, item.MaxStack)));
            _look.Carry(item.Mesh);
            Leave();
        }
        _chest = null;
    }

    private void Leave()
    {
        _isLeaving = true;
        _walker.SpeedRatio = Loot == null ? 1.0 : SpeedWithLoot;
        _walker.GoTo(_den);
    }

    private void Show(bool isStealing, Vector3 move, double delta)
    {
        if (isStealing && _chest is Vector3I chest)
        {
            _look.Search((chest + Vector3.One / 2.0f - Position) with { Y = 0.0f }, delta);
        }
        else if (!move.IsZeroApprox())
        {
            _look.Run(_walker.Facing, delta);
        }
        else
        {
            _look.Stand();
        }
    }
}
