using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>What a save keeps about the player's designs.</summary>
public sealed record DesignBookState(IReadOnlyList<BuildingDesign> Designs)
{
    public Godot.Collections.Dictionary Export() => new()
    {
        ["list"] = new Godot.Collections.Array(Designs.Select(design => (Variant)SavedDesign.Export(design))),
    };

    public static DesignBookState Import(Godot.Collections.Dictionary data) =>
        new(data.GetValueOrDefault("list", new Godot.Collections.Array()).Select(SavedDesign.Import).OfType<BuildingDesign>().ToList());
}
