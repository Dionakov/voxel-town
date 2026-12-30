using System;
using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>Lets smoke rise above fireplaces, and above the ovens and furnaces where someone works.</summary>
public partial class Fires : Node3D
{
    private const double SecondsBetweenChecks = 1.0;
    private static readonly StringName AlwaysBurning = "fireplace";
    private static readonly StringName[] BurningInUse = ["oven", "furnace"];

    private readonly IBlockSpace _blocks;
    private readonly Func<Vector3I, bool> _isInUse;
    private readonly List<FixtureNodes<Smoke>> _smokes = [];
    private double _secondsToCheck;

    /// <param name="isInUse">Whether someone works at the station at this position.</param>
    public Fires(Fixtures fixtures, IBlockSpace blocks, Func<Vector3I, bool> isInUse)
    {
        _blocks = blocks;
        _isInUse = isInUse;
        foreach (StringName key in (StringName[])[AlwaysBurning, .. BurningInUse])
        {
            FixtureNodes<Smoke> smokes = new(this, key, (_, type) => new Smoke(burnsAlways: type.Key == AlwaysBurning));
            smokes.Follow(fixtures);
            _smokes.Add(smokes);
        }
    }

    public override void _Process(double delta)
    {
        _secondsToCheck -= delta;
        if (_secondsToCheck > 0.0)
            return;
        _secondsToCheck = SecondsBetweenChecks;
        foreach (FixtureNodes<Smoke> smokes in _smokes)
        {
            foreach ((Vector3I fire, Smoke smoke) in smokes.All)
            {
                bool isBurning = _blocks.IsLoaded(fire) && (smoke.BurnsAlways || _isInUse(fire));
                if (isBurning)
                {
                    smoke.Position = Chimney.FindTop(_blocks, fire) + new Vector3(0.5f, 0.0f, 0.5f);
                }
                smoke.Emitting = isBurning;
            }
        }
    }
}
