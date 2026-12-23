using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <param name="ToTown">Its place in the list of towns.</param>
public sealed record ShipmentState(int ToTown, SavedStack Goods, double SecondsLeft)
{
    public Godot.Collections.Dictionary Export() => new()
    {
        ["to"] = ToTown,
        ["goods"] = SavedStack.Export(Goods),
        ["seconds"] = SecondsLeft,
    };

    /// <summary>Null if it can't be read.</summary>
    public static ShipmentState? Import(Variant data)
    {
        if (data.VariantType != Variant.Type.Dictionary)
            return null;
        Godot.Collections.Dictionary shipment = data.AsGodotDictionary();
        return SavedStack.Import(shipment.GetValueOrDefault("goods")) is SavedStack goods
            ? new ShipmentState(shipment.GetValueOrDefault("to", 0), goods, shipment.GetValueOrDefault("seconds", 0.0))
            : null;
    }
}

/// <summary>What a save keeps about the goods between towns.</summary>
public sealed record ShipmentsState(int DeliveredCount, IReadOnlyList<ShipmentState> Shipments)
{
    public Godot.Collections.Dictionary Export() => new()
    {
        ["delivered"] = DeliveredCount,
        ["list"] = new Godot.Collections.Array(Shipments.Select(shipment => (Variant)shipment.Export())),
    };

    public static ShipmentsState Import(Godot.Collections.Dictionary data) => new(
        data.GetValueOrDefault("delivered", 0),
        data.GetValueOrDefault("list", new Godot.Collections.Array()).Select(ShipmentState.Import).OfType<ShipmentState>().ToList());
}
