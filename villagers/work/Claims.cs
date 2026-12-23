using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Who works on what, so that two villagers don't fell the same tree. Also what nobody could reach lately.</summary>
public class Claims
{
    public const double SecondsBeforeRetry = 60.0;

    private readonly HashSet<Vector3I> _taken = [];
    private readonly Dictionary<Vector3I, double> _secondsToAvoid = [];

    public bool IsFree(Vector3I target) => !_taken.Contains(target) && !_secondsToAvoid.ContainsKey(target);

    public void Take(Vector3I target) => _taken.Add(target);

    public void Release(Vector3I target) => _taken.Remove(target);

    public void AvoidForAWhile(Vector3I target) => _secondsToAvoid[target] = SecondsBeforeRetry;

    public void Tick(double delta)
    {
        foreach (Vector3I target in _secondsToAvoid.Keys.ToList())
        {
            _secondsToAvoid[target] -= delta;
            if (_secondsToAvoid[target] <= 0.0)
            {
                _secondsToAvoid.Remove(target);
            }
        }
    }
}
