using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>The result of checking a building: which rules it meets.</summary>
/// <param name="Home">How good the home is. Null for another building, a home that isn't valid, or one that isn't loaded.</param>
public sealed record BuildingReport(BuildingType Type, IReadOnlyList<BuildingRule> Rules, HomeReport? Home = null)
{
    public bool IsValid => Rules.All(rule => rule.IsMet);
}

public readonly record struct BuildingRule(string Text, bool IsMet);
