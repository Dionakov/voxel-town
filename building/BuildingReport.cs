using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>Which rules a building meets.</summary>
public sealed record BuildingReport(BuildingType Type, IReadOnlyList<BuildingRule> Rules)
{
    public bool IsValid => Rules.All(rule => rule.IsMet);
}

public readonly record struct BuildingRule(string Text, bool IsMet);
