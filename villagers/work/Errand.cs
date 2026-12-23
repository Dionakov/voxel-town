using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>A job to do from start to end, such as felling one tree.</summary>
/// <param name="Description">What the villager is doing, to show it.</param>
/// <param name="Target">Nobody else takes it meanwhile. Null when it can be shared.</param>
/// <param name="Steps">Lazy: what's between two steps happens once the first one is done.</param>
public sealed record Errand(string Description, Vector3I? Target, IEnumerable<Step> Steps);

/// <summary>An errand, or the reason there is none, to show it.</summary>
public readonly record struct ErrandChoice(Errand? Errand, string Reason = "")
{
    public static ErrandChoice None(string reason) => new(null, reason);

    public static implicit operator ErrandChoice(Errand errand) => new(errand);
}
