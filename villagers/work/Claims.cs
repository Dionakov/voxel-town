using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>Who works on what, so that two villagers don't fell the same tree.</summary>
public class Claims
{
    private readonly HashSet<Vector3I> _taken = [];

    public bool IsTaken(Vector3I target) => _taken.Contains(target);

    public void Take(Vector3I target) => _taken.Add(target);

    public void Release(Vector3I target) => _taken.Remove(target);
}
