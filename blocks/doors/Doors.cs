using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows every door, and opens the ones somebody is close to. Nobody has to open a door, so nobody gets locked in.</summary>
[GlobalClass]
public partial class Doors : Node3D
{
    private const string LowerKey = "door";
    private const string UpperKey = "door_top";
    private const float OpenDistance = 1.6f;
    /// <summary>Beyond this, doors aren't drawn: in blocks, from the player.</summary>
    private const float DrawDistance = 160.0f;

    private readonly Dictionary<Vector3I, Door> _doors = [];
    private World _world = null!;
    private Player _player = null!;
    private Villagers _villagers = null!;

    /// <summary>Call once, before the first frame.</summary>
    public void Setup(Fixtures fixtures, World world, Player player, Villagers villagers)
    {
        _world = world;
        _player = player;
        _villagers = villagers;
        foreach ((Vector3I position, BlockType type) in fixtures.All)
        {
            Add(position, type);
        }
        fixtures.Added += Add;
        fixtures.Removed += Remove;
    }

    public override void _PhysicsProcess(double _delta)
    {
        List<Vector3> people = [_player.Position, .. _villagers.Positions];
        foreach ((Vector3I position, Door door) in _doors)
        {
            door.Visible = _player.Position.DistanceTo(door.Center) < DrawDistance && _world.IsLoaded(position);
            if (door.Visible)
            {
                bool isAlongX = _world.IsSolid(position + Vector3I.Left) || _world.IsSolid(position + Vector3I.Right);
                door.Update(isAlongX, people.Any(person => person.DistanceTo(door.Center) < OpenDistance));
            }
        }
    }

    private void Add(Vector3I position, BlockType type)
    {
        if (type.Key != LowerKey)
            return;
        Door door = new(position, type, BlockRegistry.GetByKey(UpperKey));
        _doors[position] = door;
        AddChild(door);
    }

    private void Remove(Vector3I position)
    {
        if (_doors.Remove(position, out Door? door))
        {
            door.QueueFree();
        }
    }
}
