using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>What a save keeps about a town that pioneers founded.</summary>
public sealed record NewTownState(Vector3I Flag, VillagersState Villagers, TownState Town)
{
    public Godot.Collections.Dictionary Export() => new()
    {
        ["flag"] = SavedCells.Export(Flag),
        ["villagers"] = Villagers.Export(),
        ["town"] = Town.Export(),
    };

    /// <summary>Null if the saved data doesn't say where the town is.</summary>
    public static NewTownState? Import(Variant data)
    {
        if (data.VariantType != Variant.Type.Dictionary)
            return null;
        Godot.Collections.Dictionary town = data.AsGodotDictionary();
        if (SavedCells.Import(town.GetValueOrDefault("flag")) is not Vector3I flag)
            return null;
        return new NewTownState(
            flag,
            VillagersState.Import(town.GetValueOrDefault("villagers", new Godot.Collections.Dictionary())),
            TownState.Import(town.GetValueOrDefault("town", new Godot.Collections.Dictionary())));
    }
}

/// <summary>What a save keeps about every town except the first one, and about the goods that travel between towns.</summary>
public sealed record NewTownsState(IReadOnlyList<NewTownState> Towns, ShipmentsState Shipments)
{
    public Godot.Collections.Dictionary Export() => new()
    {
        ["list"] = new Godot.Collections.Array(Towns.Select(town => (Variant)town.Export())),
        ["shipments"] = Shipments.Export(),
    };

    public static NewTownsState Import(Godot.Collections.Dictionary data) => new(
        data.GetValueOrDefault("list", new Godot.Collections.Array()).Select(NewTownState.Import).OfType<NewTownState>().ToList(),
        ShipmentsState.Import(data.GetValueOrDefault("shipments", new Godot.Collections.Dictionary())));
}
