using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>One piece of work from start to end, such as felling one tree. The villager does its steps in order.</summary>
/// <param name="Description">What the villager is doing, to show the player.</param>
/// <param name="Target">The block that the villager works at.</param>
/// <param name="Steps">The steps, created one at a time: the code between two steps runs when the first one is done.</param>
/// <param name="IsShared">Whether other villagers can work at the same block at the same time.</param>
/// <param name="IsPersonal">Whether the villager does it for themselves, such as eating or sleeping.</param>
/// <param name="DutyId">The id of the duty that this errand fulfills for the town. Null for everything around the work, such as carrying things to a chest.</param>
/// <param name="Job">The job that the villager practices with it. Null for everything around the work.</param>
public sealed record Errand(string Description, Vector3I Target, IEnumerable<Step> Steps, bool IsShared = false, bool IsPersonal = false, string? DutyId = null, string? Job = null);

/// <summary>Either an errand, or the reason why there is none, to show the player.</summary>
public readonly record struct ErrandChoice(Errand? Errand, string Reason = "")
{
    public static ErrandChoice None(string reason) => new(null, reason);

    public static implicit operator ErrandChoice(Errand errand) => new(errand);
}
