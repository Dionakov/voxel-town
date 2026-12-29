using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Draws every door, and opens those that someone is close to, away from them. Since doors
/// open by themselves, nobody can be locked in.
/// </summary>
[GlobalClass]
public partial class Doors : Node3D
{
    private const string LowerKey = "door";
    private const string UpperKey = "door_top";
    private const float OpenDistance = 1.6f;
    /// <summary>How far from the player doors are drawn, in blocks.</summary>
    private const float DrawDistance = 160.0f;

    private readonly FixtureNodes<Door> _doors;
    private World _world = null!;
    private Player _player = null!;
    private Town _town = null!;

    public Doors() => _doors = new FixtureNodes<Door>(this, LowerKey, (position, type) => new Door(position, type, BlockRegistry.GetByKey(UpperKey)));

    /// <summary>Call once, before the first frame.</summary>
    public void Setup(Town town, World world, Player player)
    {
        _world = world;
        _player = player;
        _town = town;
        _doors.Follow(town.Fixtures);
    }

    public override void _PhysicsProcess(double delta)
    {
        List<Vector3> people = [_player.Position, .. _town.Villagers.Positions];
        foreach ((Vector3I position, Door door) in _doors.All)
        {
            door.Visible = _player.Position.DistanceTo(door.Center) < DrawDistance && _world.IsLoaded(position);
            if (door.Visible)
            {
                bool isAlongX = _world.IsSolid(position + Vector3I.Left) || _world.IsSolid(position + Vector3I.Right);
                Vector3 nearestPerson = people.MinBy(person => person.DistanceTo(door.Center));
                door.Update(isAlongX, isOpen: nearestPerson.DistanceTo(door.Center) < OpenDistance, nearestPerson);
            }
        }
    }
}
