using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>All the villagers of one town.</summary>
[GlobalClass]
public partial class Villagers : Node3D
{
    /// <summary>
    /// How close to the middle of the view a villager must be for the player to be looking at them. It is the cosine
    /// of the angle, here about 30 degrees.
    /// </summary>
    private const float MinClosenessWatched = 0.87f;
    private const int FailuresWhenStuck = 5;
    /// <summary>The limit for all the villagers together. Exploring this many cells takes about 2 ms.</summary>
    private const int CellsExploredPerTick = 200;
    /// <summary>The heights at which to look for the ground of a road, in the order to try them.</summary>
    private static readonly int[] StepHeights = [0, 1, -1, 2, -2];

    [Export]
    public PackedScene VillagerScene { get; set; } = null!;

    public IReadOnlyList<Villager> All => _villagers;
    public int Count => _villagers.Count;
    /// <summary>Whether the world is loaded around at least one villager. If not, nobody moves or works.</summary>
    public bool IsAnybodyThere => _villagers.Any(IsPresent);
    public IEnumerable<Vector3> Positions => ListVisible().Select(villager => villager.Position);
    /// <summary>
    /// Changes when a villager is added or removed, gets an order or ends an errand, so that the game knows there is
    /// something to save. Strolling doesn't change it.
    /// </summary>
    public int Revision => _changeCount + _villagers.Sum(villager => villager.Worker.Revision);
    public Claims Claims { get; } = new();
    public Footfall Footfall { get; } = new();
    /// <summary>Finds work for the villagers. Without it, they only stroll.</summary>
    public TownWork? Work { get; set; }

    private int _changeCount;
    /// <summary>The index of the last villager who was given an errand, in the list of villagers whose chunk is loaded.</summary>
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
    /// <summary>The villager that the player is looking at. Null if there is none.</summary>
    private Villager? _watched;

    /// <summary>Call once, before adding any villager.</summary>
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

    /// <summary>Adds the saved villagers. Call it after Setup(), while there are no villagers yet.</summary>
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

    /// <summary>Removes the villager from this town. Returns their state, so that they can be added to another town.</summary>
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

    /// <summary>Makes up a person for a villager who has none. This happens with the debug keys and in old saves.</summary>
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

    /// <summary>The villager on that line who is nearest to its start. Null if there is none.</summary>
    public Villager? FindOnLine(Vector3 start, Vector3 end) => ListVisible()
        .Where(villager => villager.IsBetween(start, end))
        .MinBy(villager => villager.Position.DistanceSquaredTo(start));

    /// <summary>
    /// The villager nearest to the middle of the view, among those close enough for the player to read
    /// their tag. Null if there is none.
    /// </summary>
    /// <param name="direction">The direction of the view, with a length of 1.</param>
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
            // Footfall shows the player where a road is useful, so strolling doesn't count.
            if (villager.Worker.IsBusy && villager.Cell != previousCell)
            {
                Footfall.Add(villager.Cell);
            }
        }
        Footfall.Tick(delta);
    }

    private IEnumerable<Villager> ListVisible() => _villagers.Where(villager => villager.Visible);

    /// <summary>
    /// Whether the villager can be simulated. In a chunk that isn't loaded, every block reads as
    /// air, so the villager would fall.
    /// </summary>
    private bool IsPresent(Villager villager) => !villager.Worker.IsAway && _isLoaded(villager.Cell);

    /// <summary>
    /// Moves a position of a route to the real height of the road, which goes up and down by whole blocks. Null
    /// if the world isn't loaded there.
    /// </summary>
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

    /// <summary>
    /// The next villager who wants an errand. Everyone gets a turn: always starting from the first one would leave
    /// the last ones of a large town without an answer.
    /// </summary>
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

    /// <summary>
    /// Continues the path searches, with a limit on the cells explored in each tick. Without the limit, an order to a
    /// whole crowd or a place that can't be reached would freeze the game.
    /// </summary>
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

    /// <summary>
    /// Whether the search can start. The chunk of the destination may not be loaded yet, just after the world is
    /// loaded. The villager waits in that case, instead of giving up.
    /// </summary>
    private bool CanFindPath(Villager villager) => villager.NeedsPath && villager.Destination is Vector3I destination && _isLoaded(destination);
}
