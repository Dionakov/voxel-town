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
                bool isAlongX = IsAlongX(position);
                Vector3 nearestPerson = people.MinBy(person => person.DistanceTo(door.Center));
                door.Update(isAlongX, IsSecondOfPair(position, isAlongX), isOpen: nearestPerson.DistanceTo(door.Center) < OpenDistance, nearestPerson);
            }
        }
    }

    /// <summary>Whether the wall around a door runs along x. Between two other doors, there is no wall to look at.</summary>
    private bool IsAlongX(Vector3I door)
    {
        if (_world.IsSolid(door + Vector3I.Left) || _world.IsSolid(door + Vector3I.Right))
            return true;
        bool isAlongZ = _world.IsSolid(door + Vector3I.Forward) || _world.IsSolid(door + Vector3I.Back);
        return !isAlongZ && (_doors.All.ContainsKey(door + Vector3I.Left) || _doors.All.ContainsKey(door + Vector3I.Right));
    }

    /// <summary>Doors side by side go in pairs. The second one of each pair opens the other way, so that both open from the middle.</summary>
    private bool IsSecondOfPair(Vector3I door, bool isAlongX)
    {
        Vector3I before = isAlongX ? Vector3I.Left : Vector3I.Forward;
        int doorsBefore = 0;
        while (_doors.All.ContainsKey(door + (doorsBefore + 1) * before))
        {
            doorsBefore++;
        }
        return doorsBefore % 2 == 1;
    }
}
