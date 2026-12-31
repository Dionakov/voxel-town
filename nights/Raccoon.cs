using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// A raccoon that comes at night. It takes an armful of goods from a chest that it can reach, and
/// runs back to where it came from. If it finds nothing and isn't alone, it attacks somebody outside instead. It
/// bites those who hit it. When it is beaten, it drops what it stole.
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
    /// <summary>Slow enough that villagers can catch it.</summary>
    private const double SpeedWithLoot = 0.7;
    /// <summary>How far it looks for people, in blocks.</summary>
    private const float HuntDistance = 40.0f;
    private const double SpeedWhenBeaten = 1.3;
    private const double Strength = 20.0;
    private const double BiteDamage = 5.0;
    private const double SecondsBetweenBites = 1.5;
    private const float BiteReach = 1.8f;
    private static readonly Vector3 BodySize = new(0.9f, 0.9f, 0.9f);
    private static readonly AudioStream HitSound = GD.Load<AudioStream>("res://sounds/hit_body.tres");

    private readonly Walker _walker;
    private readonly WalkGrid _grid;
    private readonly Chests _chests;
    private readonly Health _health = new(Strength);
    private readonly AudioStreamPlayer3D _sound = new() { Stream = HitSound, MaxDistance = 32.0f, UnitSize = 5.0f, VolumeDb = -6.0f, MaxPolyphony = 3 };
    private readonly RaccoonLook _look = new();
    private readonly ISet<Vector3I> _groupTargets;
    private readonly Func<IEnumerable<IFighter>> _listPrey;
    private readonly Chase _chase;
    private readonly HashSet<Vector3I> _triedChests = [];
    private readonly HashSet<IFighter> _triedPrey = [];
    /// <summary>The person it runs after. Null if it doesn't hunt.</summary>
    private IFighter? _prey;
    private double _secondsLeft = SecondsInTown;
    private double _secondsStealing;
    private Vector3I? _chest;
    /// <summary>The cell beside the chest, where it steals.</summary>
    private Vector3I _chestSide;
    private bool _isLeaving;
    /// <summary>The last person who hit it, or whom it attacks.</summary>
    private IFighter? _opponent;
    private double _secondsToBite;

    /// <param name="grid">The cells where it can walk. It can't open doors.</param>
    /// <param name="den">Where it appears, and disappears again.</param>
    /// <param name="groupTargets">The chests that the raccoons of the same night have chosen. They try not to choose the same ones.</param>
    /// <param name="listPrey">The people it can attack. It returns nobody to a raccoon that comes alone.</param>
    public Raccoon(WalkGrid grid, Pathfinder pathfinder, Chests chests, Vector3I den, ISet<Vector3I> groupTargets, Func<IEnumerable<IFighter>> listPrey)
    {
        _walker = new Walker(grid, pathfinder, new WalkerSpeeds { Walk = 3.5 }, den, walkedDistanceTotal: 0.0);
        _grid = grid;
        _chests = chests;
        _groupTargets = groupTargets;
        _listPrey = listPrey;
        _chase = new Chase(_walker);
        Den = den;
        Position = _walker.Position;
        AddChild(_look);
        AddChild(_sound);
    }

    public Vector3I Den { get; }

    /// <summary>Whether it is back where it came from, or has vanished on the way.</summary>
    public bool IsGone { get; private set; }
    /// <summary>Whether it is still worth fighting. Once it is beaten, it only runs away.</summary>
    public bool IsThreat => !IsGone && !_health.IsDown;
    public bool IsFighting => _opponent != null;
    /// <summary>What it stole. Null if it has nothing.</summary>
    public ItemStack? Loot { get; private set; }
    public Vector3I Cell => _walker.Cell;
    public bool NeedsPath => _walker.NeedsPath;

    /// <inheritdoc cref="Walker.FindPath"/>
    public int FindPath(int maxCells) => _walker.FindPath(maxCells);

    /// <summary>Whether the line between the two points crosses its body.</summary>
    public bool IsBetween(Vector3 start, Vector3 end) =>
        new Aabb(Position - new Vector3(BodySize.X, 0.0f, BodySize.Z) / 2.0f, BodySize).IntersectsSegment(start, end);

    public void Tick(double delta)
    {
        _secondsLeft -= delta;
        if (_secondsLeft <= 0.0 && !_isLeaving)
        {
            Leave();
        }
        Bite(delta);
        bool isStealing = false;
        if (_prey != null)
        {
            Hunt(_prey);
        }
        else if (_walker.Destination == null)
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

    /// <summary>Ends its raid, wherever it is.</summary>
    public void Vanish()
    {
        IsGone = true;
        QueueFree();
    }

    public void TakeHit(double damage, IFighter opponent)
    {
        if (!IsThreat)
            return;
        _health.Hit(damage);
        _opponent = opponent;
        // It has to start stealing again.
        _secondsStealing = 0.0;
        PlayHit();
        _look.Flinch();
        if (_health.IsDown)
        {
            DropLoot();
            Leave();
        }
    }

    private void DropLoot()
    {
        if (Loot is ItemStack loot)
        {
            _chests.Add(loot.Item, loot.Count);
        }
        Loot = null;
        _look.Carry(null);
    }

    /// <summary>Bites back when it can reach the person who hit it. It doesn't stop what it is doing.</summary>
    private void Bite(double delta)
    {
        _secondsToBite -= delta;
        if (_secondsToBite > 0.0 || !IsThreat || _opponent == null || Position.DistanceTo(_opponent.Position) > BiteReach)
            return;
        _secondsToBite = SecondsBetweenBites;
        _opponent.Health.Hit(BiteDamage);
        PlayHit();
        if (_opponent.Health.IsDown)
        {
            _opponent = null;
            Leave();
        }
    }

    private void PlayHit()
    {
        if (IsInsideTree())
        {
            _sound.Play();
        }
    }

    private void GoToNextChest()
    {
        _chest = _triedChests.Count < MaxChests ? FindChest(position => !_groupTargets.Contains(position)) ?? FindChest(_ => true) : null;
        if (_chest is not Vector3I next)
        {
            ChoosePrey();
            return;
        }
        _triedChests.Add(next);
        _groupTargets.Add(next);
        _secondsStealing = 0.0;
        if (_grid.ListCellsAround([next], Cell) is { Count: > 0 } sides)
        {
            _chestSide = sides[0];
            _walker.GoTo(_chestSide);
        }
    }

    private Vector3I? FindChest(Func<Vector3I, bool> isGood) =>
        _chests.FindNearest(Cell, (position, chest) => !chest.IsEmpty && !_triedChests.Contains(position) && isGood(position));

    /// <summary>Goes for the nearest person that it hasn't tried to reach yet. Leaves if there is none.</summary>
    private void ChoosePrey()
    {
        _prey = _listPrey()
            .Where(person => !person.Health.IsDown && !_triedPrey.Contains(person) && person.Position.DistanceTo(Position) <= HuntDistance)
            .MinBy(person => person.Position.DistanceSquaredTo(Position));
        if (_prey == null)
        {
            Leave();
        }
        else
        {
            _triedPrey.Add(_prey);
        }
    }

    private void Hunt(IFighter prey)
    {
        if (prey.Health.IsDown)
        {
            // Another raccoon was faster.
            Leave();
        }
        else if (Position.DistanceTo(prey.Position) <= BiteReach)
        {
            _chase.Stop();
            _opponent = prey;
        }
        else if (!_chase.Follow(WorldCoords.WorldToBlock(prey.Position)))
        {
            ChoosePrey();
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
        _prey = null;
        _walker.SpeedRatio = _health.IsDown ? SpeedWhenBeaten : Loot == null ? 1.0 : SpeedWithLoot;
        _walker.GoTo(Den);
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
