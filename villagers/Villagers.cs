using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Every villager in the world. They are not saved yet.</summary>
[GlobalClass]
public partial class Villagers : Node3D
{
    private static readonly Color[] ShirtColors =
    [
        new("c0504d"), new("4f81bd"), new("9bbb59"), new("e0a030"), new("8064a2"), new("3f9c9c"), new("d9d2c0"), new("7a5a3c"),
    ];

    [Export]
    public PackedScene VillagerScene { get; set; } = null!;

    public int Count => _villagers.Count;

    private readonly List<Villager> _villagers = [];
    private readonly SeededRandom _random = new(GD.Randi());
    private Func<Vector3I, bool> _isLoaded = null!;
    private WalkGrid _grid = null!;
    private Pathfinder _pathfinder = null!;

    /// <summary>Call once, before the first villager.</summary>
    public void Setup(WalkGrid grid, Func<Vector3I, bool> isLoaded)
    {
        _grid = grid;
        _pathfinder = new Pathfinder(grid);
        _isLoaded = isLoaded;
    }

    public void Add(Vector3I cell)
    {
        Villager villager = VillagerScene.Instantiate<Villager>();
        villager.Setup(
            new Walker(_grid, _pathfinder, new WalkerSpeeds(), cell),
            new Stroll(_grid, _pathfinder, _random, cell),
            ShirtColors[_villagers.Count % ShirtColors.Length]);
        AddChild(villager);
        villager.ResetPhysicsInterpolation();
        _villagers.Add(villager);
    }

    public void SendAllTo(Vector3I cell)
    {
        foreach (Villager villager in _villagers)
        {
            villager.SendTo(cell);
        }
    }

    public bool OverlapsBlock(Vector3I blockPosition) =>
        _villagers.Any(villager => villager.OverlapsBlock(blockPosition));

    public override void _PhysicsProcess(double delta) => Tick(delta);

    public void Tick(double delta)
    {
        // Unloaded chunks read as air: wait for the ground to come back.
        List<Villager> present = _villagers.Where(villager => _isLoaded(villager.Cell)).ToList();
        // One search per tick at most: a crowd that gets an order would freeze the game for several frames.
        present.Find(villager => villager.NeedsPath)?.FindPath();
        foreach (Villager villager in present)
        {
            villager.Tick(delta);
        }
    }
}
