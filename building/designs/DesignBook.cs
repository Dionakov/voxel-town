using System;
using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>The designs that the player saved, in the order in which they were saved.</summary>
public class DesignBook
{
    private readonly List<BuildingDesign> _designs = [];

    public IReadOnlyList<BuildingDesign> All => _designs;

    /// <summary>The designs of each category, in alphabetical order of the categories.</summary>
    public IEnumerable<IGrouping<string, BuildingDesign>> ByCategory =>
        _designs.GroupBy(design => design.Category).OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase);

    public void Add(BuildingDesign design) => _designs.Add(design);

    public void Remove(BuildingDesign design) => _designs.Remove(design);

    /// <summary>Puts a changed design in the place of the original.</summary>
    public void Replace(BuildingDesign original, BuildingDesign changed) => _designs[_designs.IndexOf(original)] = changed;

    /// <summary>A name that isn't used yet, such as "Home 1" or "Home 2".</summary>
    public string MakeName(BuildingType type) => Enumerable.Range(1, _designs.Count + 1)
        .Select(number => $"{type.Name} {number}")
        .First(name => _designs.All(design => design.Name != name));

    public DesignBookState GetState() => new(_designs.ToList());

    public void Restore(DesignBookState state)
    {
        _designs.Clear();
        _designs.AddRange(state.Designs);
    }
}
