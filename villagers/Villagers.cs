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
    private World _world = null!;
    private WalkGrid _grid = null!;
    private Pathfinder _pathfinder = null!;

    /// <summary>Call once, before the first villager.</summary>
    public void Setup(World world)
    {
        _world = world;
        _grid = new WalkGrid(world.IsSolid, world.IsWater);
        _pathfinder = new Pathfinder(_grid);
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

    public override void _PhysicsProcess(double delta)
    {
        foreach (Villager villager in _villagers)
        {
            // Unloaded chunks read as air: wait for the ground to come back.
            if (_world.IsLoaded(villager.Cell))
            {
                villager.Tick(delta);
            }
        }
    }
}
