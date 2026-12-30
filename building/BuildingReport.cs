using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>The result of checking a building: which rules it meets.</summary>
/// <param name="Comforts">The rules for a comfortable building. A building is valid without them.</param>
public sealed record BuildingReport(BuildingType Type, IReadOnlyList<BuildingRule> Rules, IReadOnlyList<BuildingRule> Comforts)
{
    public bool IsValid => Rules.All(rule => rule.IsMet);
    public bool IsComfortable => IsValid && Comforts.Count > 0 && Comforts.All(comfort => comfort.IsMet);
}

public readonly record struct BuildingRule(string Text, bool IsMet);
