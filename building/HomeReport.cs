using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>How good a home is. It is only known when the whole room is loaded.</summary>
/// <param name="Level">The place of its level in BuildingType.HomeLevels, from 0 for a cramped home.</param>
/// <param name="NextRules">What the next level needs. Empty at the highest level.</param>
/// <param name="Beds">All the beds in the room, including this one.</param>
public sealed record HomeReport(int Level, string Name, string? NextName, IReadOnlyList<BuildingRule> NextRules, IReadOnlySet<Vector3I> Beds);
