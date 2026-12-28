using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// The blocks that one villager recently failed to reach. They are forgotten after a while,
/// because the way may be open again.
/// </summary>
public class OutOfReach
{
    private const double SecondsBeforeRetry = 60.0;

    private readonly Dictionary<Vector3I, double> _secondsLeft = [];

    public bool Contains(Vector3I target) => _secondsLeft.ContainsKey(target);

    public bool Any(Func<Vector3I, bool> condition) => _secondsLeft.Keys.Any(condition);

    public void Add(Vector3I target) => _secondsLeft[target] = SecondsBeforeRetry;

    public void Tick(double delta)
    {
        foreach (Vector3I target in _secondsLeft.Keys.ToList())
        {
            _secondsLeft[target] -= delta;
            if (_secondsLeft[target] <= 0.0)
            {
                _secondsLeft.Remove(target);
            }
        }
    }
}
