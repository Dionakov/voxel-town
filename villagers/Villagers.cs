using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Every villager in the world.</summary>
[GlobalClass]
public partial class Villagers : Node3D
{
    [Export]
    public PackedScene VillagerScene { get; set; } = null!;

    public IReadOnlyList<Villager> All => _villagers;
    public int Count => _villagers.Count;
    public IEnumerable<Vector3> Positions => _villagers.Select(villager => villager.Position);
    /// <summary>Changes when villagers are added or get an order, not when they walk: strolling isn't worth a save.</summary>
    public int Revision { get; private set; }

    private readonly List<Villager> _villagers = [];
    private readonly SeededRandom _random = new(GD.Randi());
    private Func<Vector3I, bool> _isLoaded = null!;
    private WalkGrid _grid = null!;
    private Pathfinder _pathfinder = null!;
    private VillagerSkins _skins = null!;
    private Traits _traits = null!;
    private PeopleMaker _peopleMaker = null!;

    /// <summary>Call once, before the first villager.</summary>
    public void Setup(WalkGrid grid, Func<Vector3I, bool> isLoaded, VillagerSkins skins, Traits traits)
    {
        _grid = grid;
        _pathfinder = new Pathfinder(grid);
        _isLoaded = isLoaded;
        _skins = skins;
        _traits = traits;
        _peopleMaker = new PeopleMaker(traits, skins, _random);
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
        villager.Setup(
            walker,
            new Stroll(_grid, _pathfinder, _random, state.StrollCenter),
            person,
            _skins.Find(person.SkinName) ?? _skins.Pick(_villagers.Count),
            state.Bed);
        AddChild(villager);
        villager.ResetPhysicsInterpolation();
        _villagers.Add(villager);
        Revision += 1;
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
        Revision += 1;
    }

    public bool OverlapsBlock(Vector3I blockPosition) =>
        _villagers.Any(villager => villager.OverlapsBlock(blockPosition));

    public override void _PhysicsProcess(double delta) => Tick(delta);

    public void Tick(double delta)
    {
        // Unloaded chunks read as air: wait for the ground to come back.
        List<Villager> present = _villagers.Where(villager => _isLoaded(villager.Cell)).ToList();
        // One search per tick at most: a crowd that gets an order would freeze the game for several frames.
        present.Find(CanFindPath)?.FindPath();
        foreach (Villager villager in present)
        {
            villager.Tick(delta);
        }
    }

    /// <summary>Just after loading a world, the destination may not be there yet: wait instead of giving up.</summary>
    private bool CanFindPath(Villager villager) => villager.NeedsPath && villager.Destination is Vector3I destination && _isLoaded(destination);
}
