using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Every villager in the world.</summary>
[GlobalClass]
public partial class Villagers : Node3D, ISavedPart
{
    private static readonly Color[] ShirtColors =
    [
        new("c0504d"), new("4f81bd"), new("9bbb59"), new("e0a030"), new("8064a2"), new("3f9c9c"), new("d9d2c0"), new("7a5a3c"),
    ];

    [Export]
    public PackedScene VillagerScene { get; set; }

    public int Count => _villagers.Count;
    /// <summary>Changes when villagers are added or get an order, not when they walk: strolling isn't worth a save.</summary>
    public int Revision { get; private set; }

    private readonly List<Villager> _villagers = [];
    private readonly SeededRandom _random = new(GD.Randi());
    private Func<Vector3I, bool> _isLoaded;
    private WalkGrid _grid;
    private Pathfinder _pathfinder;

    /// <summary>Call once, before the first villager.</summary>
    public void Setup(WalkGrid grid, Func<Vector3I, bool> isLoaded)
    {
        _grid = grid;
        _pathfinder = new Pathfinder(grid);
        _isLoaded = isLoaded;
    }

    public void Add(Vector3I cell) => Add(new VillagerState(cell, StrollCenter: cell));

    /// <summary>In the order they were added: their shirt color depends on it.</summary>
    public Godot.Collections.Dictionary ExportData() =>
        new() { ["list"] = new Godot.Collections.Array(_villagers.Select(villager => (Variant)villager.GetState().Export())) };

    /// <summary>Call after Setup(), before there are any villagers.</summary>
    public void ImportData(Godot.Collections.Dictionary data)
    {
        foreach (Variant savedVillager in data.GetValueOrDefault("list", new Godot.Collections.Array()))
        {
            if (VillagerState.Import(savedVillager) is VillagerState state)
            {
                Add(state);
            }
            else
            {
                GD.PushWarning($"Villagers: unreadable saved villager {savedVillager}, lost");
            }
        }
    }

    private void Add(VillagerState state)
    {
        Villager villager = VillagerScene.Instantiate<Villager>();
        Walker walker = new(_grid, _pathfinder, new WalkerSpeeds(), state.Cell);
        if (state.Destination is Vector3I destination)
        {
            walker.GoTo(destination);
        }
        villager.Setup(
            walker,
            new Stroll(_grid, _pathfinder, _random, state.StrollCenter),
            ShirtColors[_villagers.Count % ShirtColors.Length]);
        AddChild(villager);
        villager.ResetPhysicsInterpolation();
        _villagers.Add(villager);
        Revision += 1;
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
    private bool CanFindPath(Villager villager) => villager.NeedsPath && _isLoaded(villager.Destination.Value);
}
