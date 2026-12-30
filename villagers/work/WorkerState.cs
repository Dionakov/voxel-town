using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>
/// What a save keeps about a villager's work. The current errand isn't saved: after loading,
/// the villager looks for a new one.
/// </summary>
/// <param name="Practice">How long they have worked in each job, in seconds.</param>
/// <param name="Health">Null in worlds from before raccoons could be fought.</param>
public sealed record WorkerState(
    IReadOnlyList<string> Jobs,
    double Food,
    double Rest,
    IReadOnlyList<SavedStack> Load,
    string? ToolId = null,
    string? CartId = null,
    string? CrewId = null,
    IReadOnlyDictionary<StringName, int>? Made = null,
    int BlocksBuilt = 0,
    IReadOnlyList<string>? OwnOrder = null,
    IReadOnlyDictionary<string, double>? Practice = null,
    HealthState? Health = null,
    string? WeaponId = null);
