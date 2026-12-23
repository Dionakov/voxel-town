using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>What one villager couldn't get to lately. They try again after a while: the way may be open.</summary>
public class OutOfReach
{
    public const double SecondsBeforeRetry = 60.0;

    private readonly Dictionary<Vector3I, double> _secondsLeft = [];

    public bool Contains(Vector3I target) => _secondsLeft.ContainsKey(target);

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
