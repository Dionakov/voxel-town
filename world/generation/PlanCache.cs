using System;
using System.Collections.Generic;
using System.Threading;
using Godot;

namespace VoxelTown;

/// <summary>
/// Keeps the latest plans, so that neighboring chunks don't each compute them again. Several workers use the
/// cache at once. Two of them may build the same plan, which wastes a little time but gives the same result.
/// </summary>
/// <param name="build">Builds the plan for a position. It must always return the same plan for the same position, or null if there is nothing there.</param>
public class PlanCache<TPlan>(int maxPlans, Func<Vector2I, TPlan> build)
{
    private readonly Dictionary<Vector2I, TPlan> _plans = [];
    private readonly Queue<Vector2I> _oldestFirst = [];
    private readonly Lock _lock = new();

    public TPlan GetPlan(Vector2I position)
    {
        lock (_lock)
        {
            if (_plans.TryGetValue(position, out TPlan? existing))
                return existing;
        }
        TPlan plan = build(position);
        lock (_lock)
        {
            // Another worker may have added the same plan meanwhile.
            if (!_plans.ContainsKey(position))
            {
                if (_plans.Count >= maxPlans)
                {
                    _plans.Remove(_oldestFirst.Dequeue());
                }
                _oldestFirst.Enqueue(position);
            }
            _plans[position] = plan;
        }
        return plan;
    }
}
