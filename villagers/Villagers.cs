using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Every villager of a town.</summary>
[GlobalClass]
public partial class Villagers : Node3D
{
    /// <summary>The cosine of the angle from the middle of the view, about 30 degrees.</summary>
    private const float MinClosenessWatched = 0.87f;
    private const int FailuresWhenStuck = 5;
    /// <summary>For all of them together: about 2 ms.</summary>
    private const int CellsExploredPerTick = 200;
    /// <summary>Tried in that order.</summary>
    private static readonly int[] StepHeights = [0, 1, -1, 2, -2];

    [Export]
    public PackedScene VillagerScene { get; set; } = null!;

    public IReadOnlyList<Villager> All => _villagers;
    public int Count => _villagers.Count;
    /// <summary>False when the world is unloaded around all of them, so they stand still.</summary>
    public bool IsAnybodyThere => _villagers.Any(IsPresent);
    public IEnumerable<Vector3> Positions => ListVisible().Select(villager => villager.Position);
    /// <summary>Changes when villagers are added get an order or end an errand, not when they walk: strolling isn't worth a save.</summary>
    public int Revision => _changeCount + _villagers.Sum(villager => villager.Worker.Revision);
    public Claims Claims { get; } = new();
    public Footfall Footfall { get; } = new();
    /// <summary>Tells villagers what to do. Without it they stroll.</summary>
    public TownWork? Work { get; set; }

    private int _changeCount;
    /// <summary>In the villagers whose place is loaded.</summary>
    private int _lastAsked;

    private readonly List<Villager> _villagers = [];
    private readonly SeededRandom _random = new(GD.Randi());
    private Func<Vector3I, bool> _isLoaded = null!;
    private WalkGrid _grid = null!;
    private Pathfinder _pathfinder = null!;
    private VillagerSkins _skins = null!;
    private Traits _traits = null!;
    private ItemCatalog _items = null!;
    private PeopleMaker _peopleMaker = null!;
    private Chats _chats = null!;
    /// <summary>By the player. Null for nobody.</summary>
    private Villager? _watched;

    /// <summary>Call once, before the first villager.</summary>
    public void Setup(WalkGrid grid, Func<Vector3I, bool> isLoaded, VillagerSkins skins, Traits traits, ItemCatalog items)
    {
        _grid = grid;
        _pathfinder = new Pathfinder(grid);
        _isLoaded = isLoaded;
        _skins = skins;
        _traits = traits;
        _items = items;
        _peopleMaker = new PeopleMaker(traits, skins, _random);
        _chats = new Chats(_random);
    }

    public void Add(Vector3I cell) => Add(new VillagerState(cell, StrollCenter: cell));

    public VillagersState GetState() => new(_villagers.Select(villager => villager.GetState()).ToList());

    /// <summary>Call after Setup(), before there are any villagers.</summary>
    public void Restore(VillagersState state)
    {
        foreach (VillagerState villager in state.Villagers)
        {
            Add(villager);
        }
    }

    public void Add(VillagerState state)
    {
        Person person = state.Person ?? MakePerson(state.SkinName);
        Trait trait = _traits.Find(person.TraitId) ?? _traits.Ordinary;
        Villager villager = VillagerScene.Instantiate<Villager>();
        Walker walker = new(_grid, _pathfinder, new WalkerSpeeds { Walk = WalkerSpeeds.DefaultWalk * trait.WalkSpeedRatio }, state.Cell);
        if (state.Destination is Vector3I destination)
        {
            walker.GoTo(destination);
        }
        Worker worker = new(walker, trait, Claims);
        if (state.Worker != null)
        {
            worker.Restore(state.Worker, _items);
        }
        villager.Setup(
            worker,
            new Stroll(_grid, _pathfinder, _random, state.StrollCenter),
            person,
            _skins.Find(person.SkinName) ?? _skins.Pick(_villagers.Count),
            state.Bed);
        AddChild(villager);
        villager.ResetPhysicsInterpolation();
        _villagers.Add(villager);
        _changeCount += 1;
    }

    /// <summary>Returns what to add them with somewhere else.</summary>
    public VillagerState Remove(Villager villager)
    {
        villager.Worker.Stop();
        _chats.Forget(villager);
        _watched = _watched == villager ? null : _watched;
        VillagerState state = villager.GetState();
        _villagers.Remove(villager);
        villager.QueueFree();
        _changeCount += 1;
        return state;
    }

    /// <summary>For villagers from debug keys and old saves.</summary>
    private Person MakePerson(string? skinName)
    {
        Person person = _peopleMaker.Make(TraitKind.Ordinary, _villagers.Select(villager => villager.Person.Name));
        return person with { SkinName = (_skins.Find(skinName) ?? _skins.Pick(_villagers.Count)).Name };
    }

    public void SendAllTo(Vector3I cell)
    {
        foreach (Villager villager in _villagers)
        {
            villager.SendTo(cell);
        }
        _changeCount += 1;
    }

    public bool OverlapsBlock(Vector3I blockPosition) =>
        ListVisible().Any(villager => villager.OverlapsBlock(blockPosition));

    /// <summary>The nearest to the start, among the villagers on that line. Null if there's none.</summary>
    public Villager? FindOnLine(Vector3 start, Vector3 end) => ListVisible()
        .Where(villager => villager.IsBetween(start, end))
        .MinBy(villager => villager.Position.DistanceSquaredTo(start));

    /// <summary>The one nearest to the middle of the view, among those close enough to read their tag. Null if there's none.</summary>
    /// <param name="direction">1 long.</param>
    public Villager? FindWatched(Vector3 eyes, Vector3 direction) => ListVisible()
        .Where(villager => villager.Position.DistanceTo(eyes) <= VillagerTag.ReadingDistance)
        .Select(villager => (Villager: villager, Closeness: (villager.Middle - eyes).Normalized().Dot(direction)))
        .Where(seen => seen.Closeness >= MinClosenessWatched)
        .OrderByDescending(seen => seen.Closeness)
        .Select(seen => seen.Villager)
        .FirstOrDefault();

    public override void _Process(double delta)
    {
        if (GetViewport().GetCamera3D() is not Camera3D camera)
            return;
        Villager? watched = FindWatched(camera.GlobalPosition, -camera.GlobalBasis.Z);
        if (watched == _watched)
            return;
        if (_watched != null)
        {
            _watched.IsWatched = false;
        }
        if (watched != null)
        {
            watched.IsWatched = true;
        }
        _watched = watched;
    }

    public override void _PhysicsProcess(double delta) => Tick(delta);

    public void Tick(double delta)
    {
        foreach (Villager villager in _villagers.Where(villager => villager.Worker.IsAway))
        {
            villager.Travel(FindGround(villager.Worker.RoadPosition), delta);
        }
        List<Villager> present = _villagers.Where(IsPresent).ToList();
        FindPaths(present);
        // One errand per tick at most: looking for one is slow.
        if (Work != null && FindNextIdle(present) is Villager idle)
        {
            idle.Worker.Start(Work.FindErrand(idle.Worker, idle.Bed));
        }
        _chats.Tick(present, delta);
        foreach (Villager villager in present)
        {
            if (villager.Worker.FailuresInARow >= FailuresWhenStuck && villager.Bed is Vector3I bed && _isLoaded(bed) && _grid.FindCellBeside(bed) is Vector3I cell)
            {
                villager.Worker.Rescue(cell);
            }
            Vector3I previousCell = villager.Cell;
            villager.Tick(delta);
            // Strolling is no reason for a road.
            if (villager.Worker.IsBusy && villager.Cell != previousCell)
            {
                Footfall.Add(villager.Cell);
            }
        }
        Footfall.Tick(delta);
    }

    private IEnumerable<Villager> ListVisible() => _villagers.Where(villager => villager.Visible);

    /// <summary>Unloaded chunks read as air: people there wait for the ground to come back.</summary>
    private bool IsPresent(Villager villager) => !villager.Worker.IsAway && _isLoaded(villager.Cell);

    /// <summary>The road on a hill goes up by whole blocks. Null when the world isn't loaded there.</summary>
    private Vector3? FindGround(Vector3? roadPosition)
    {
        if (roadPosition is not Vector3 position)
            return null;
        Vector3I cell = WorldCoords.WorldToBlock(position);
        foreach (int height in StepHeights)
        {
            if (_isLoaded(cell) && _grid.CanStand(cell + height * Vector3I.Up))
                return position with { Y = cell.Y + height };
        }
        return null;
    }

    /// <summary>In turns: in a big town the first ones ask again before the last ones had an answer.</summary>
    private Villager? FindNextIdle(List<Villager> present)
    {
        for (int offset = 1; offset <= present.Count; offset++)
        {
            int index = (_lastAsked + offset) % present.Count;
            if (present[index].Worker.WantsErrand)
            {
                _lastAsked = index;
                return present[index];
            }
        }
        return null;
    }

    /// <summary>One after the other, a little in each tick: a crowd that gets an order, or a place without a way to it, would freeze the game.</summary>
    private void FindPaths(IEnumerable<Villager> villagers)
    {
        int cellsLeft = CellsExploredPerTick;
        foreach (Villager villager in villagers.Where(CanFindPath))
        {
            cellsLeft -= villager.FindPath(cellsLeft);
            if (cellsLeft <= 0)
                return;
        }
    }

    /// <summary>Just after loading a world, the destination may not be there yet: wait instead of giving up.</summary>
    private bool CanFindPath(Villager villager) => villager.NeedsPath && villager.Destination is Vector3I destination && _isLoaded(destination);
}
