using Godot;

namespace VoxelTown;

/// <summary>Shows every water wheel, and turns the ones that run.</summary>
public partial class WaterWheels : Node3D
{
    private const double SecondsBetweenChecks = 0.5;
    private static readonly StringName BlockKey = "water_wheel";

    private readonly Machines _machines;
    private readonly World _world;
    private readonly FixtureNodes<WaterWheel> _wheels;
    private double _secondsToCheck;

    public WaterWheels(Fixtures fixtures, Machines machines, World world)
    {
        _machines = machines;
        _world = world;
        _wheels = new FixtureNodes<WaterWheel>(this, BlockKey, (position, type) => new WaterWheel(position, type));
        _wheels.Follow(fixtures);
    }

    public override void _Process(double delta)
    {
        _secondsToCheck -= delta;
        if (_secondsToCheck > 0.0)
            return;
        _secondsToCheck = SecondsBetweenChecks;
        foreach ((Vector3I position, WaterWheel wheel) in _wheels.All)
        {
            wheel.Visible = _world.IsLoaded(position);
            wheel.IsRunning = _machines.IsRunning(position, BlockKey);
            bool isWallBeside = _world.IsSolid(position + Vector3I.Left) || _world.IsSolid(position + Vector3I.Right);
            wheel.Face(isAlongX: !isWallBeside);
        }
    }
}
