using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>Which rules a building meets.</summary>
/// <param name="Comforts">Not needed, but good to have.</param>
public sealed record BuildingReport(BuildingType Type, IReadOnlyList<BuildingRule> Rules, IReadOnlyList<BuildingRule> Comforts)
{
    public bool IsValid => Rules.All(rule => rule.IsMet);
    public bool IsComfortable => IsValid && Comforts.Count > 0 && Comforts.All(comfort => comfort.IsMet);
}

public readonly record struct BuildingRule(string Text, bool IsMet);
