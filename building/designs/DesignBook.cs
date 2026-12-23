using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>The designs the player saved, first to last. They belong to the player, not to a town.</summary>
public class DesignBook
{
    private readonly List<BuildingDesign> _designs = [];

    public IReadOnlyList<BuildingDesign> All => _designs;

    public void Add(BuildingDesign design) => _designs.Add(design);

    public void Remove(BuildingDesign design) => _designs.Remove(design);

    /// <summary>The first free one of "Home 1", "Home 2"...</summary>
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
