using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>A job to do from start to end, such as felling one tree.</summary>
/// <param name="Description">What the villager is doing, to show it.</param>
/// <param name="Target">The block to work at.</param>
/// <param name="Steps">Lazy: what's between two steps happens once the first one is done.</param>
/// <param name="IsShared">Others can work there meanwhile.</param>
public sealed record Errand(string Description, Vector3I Target, IEnumerable<Step> Steps, bool IsShared = false);

/// <summary>An errand, or the reason there is none, to show it.</summary>
public readonly record struct ErrandChoice(Errand? Errand, string Reason = "")
{
    public static ErrandChoice None(string reason) => new(null, reason);

    public static implicit operator ErrandChoice(Errand errand) => new(errand);
}
