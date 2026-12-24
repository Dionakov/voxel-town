using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// What a save keeps about the construction sites. Each site is saved with its own copy of the design, because
/// the player may delete the original.
/// </summary>
public sealed record ConstructionSitesState(IReadOnlyList<ConstructionSite> Sites)
{
    public Godot.Collections.Dictionary Export() => new() { ["list"] = new Godot.Collections.Array(Sites.Select(site => (Variant)ExportSite(site))) };

    public static ConstructionSitesState Import(Godot.Collections.Dictionary data) =>
        new(data.GetValueOrDefault("list", new Godot.Collections.Array()).Select(ImportSite).OfType<ConstructionSite>().ToList());

    private static Godot.Collections.Dictionary ExportSite(ConstructionSite site)
    {
        Godot.Collections.Dictionary saved = new()
        {
            ["origin"] = SavedCells.Export(site.Origin),
            ["design"] = SavedDesign.Export(site.Design),
        };
        if (site.TakesDown is ConstructionSite demolition)
        {
            saved["takes_down"] = ExportSite(demolition);
        }
        return saved;
    }

    private static ConstructionSite? ImportSite(Variant saved) =>
        saved.VariantType == Variant.Type.Dictionary
        && SavedCells.Import(saved.AsGodotDictionary().GetValueOrDefault("origin")) is Vector3I origin
        && SavedDesign.Import(saved.AsGodotDictionary().GetValueOrDefault("design")) is BuildingDesign design
            ? new ConstructionSite(origin, design, ImportSite(saved.AsGodotDictionary().GetValueOrDefault("takes_down")))
            : null;
}
