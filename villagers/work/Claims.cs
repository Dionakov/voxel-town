using System;
using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>Remembers which blocks are being worked on, so that two villagers don't fell the same tree.</summary>
public class Claims
{
    private readonly HashSet<Vector3I> _taken = [];

    public bool IsTaken(Vector3I target) => _taken.Contains(target);

    public void Take(Vector3I target) => _taken.Add(target);

    public void Release(Vector3I target) => _taken.Remove(target);

    /// <summary>
    /// Claims several blocks until the result is disposed. In the steps of an errand, declare it with "using": the
    /// claims then end with the errand, even if it fails.
    /// </summary>
    public Hold TakeAll(IReadOnlyCollection<Vector3I> targets)
    {
        _taken.UnionWith(targets);
        return new Hold(this, targets);
    }

    public sealed class Hold(Claims claims, IReadOnlyCollection<Vector3I> targets) : IDisposable
    {
        public void Dispose() => claims._taken.ExceptWith(targets);
    }
}
