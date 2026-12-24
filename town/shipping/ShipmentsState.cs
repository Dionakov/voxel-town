using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>The goods are in the load of the carrier.</summary>
/// <param name="HomeIndex">In the list of towns.</param>
/// <param name="DestinationIndex">In the list of towns.</param>
/// <param name="CarrierIndex">Among the villagers of their home.</param>
public sealed record TripState(int HomeIndex, int DestinationIndex, int CarrierIndex, double SecondsEachWay, double SecondsLeft, bool IsReturning)
{
    public Godot.Collections.Dictionary Export() => new()
    {
        ["home"] = HomeIndex,
        ["to"] = DestinationIndex,
        ["carrier"] = CarrierIndex,
        ["seconds_each_way"] = SecondsEachWay,
        ["seconds"] = SecondsLeft,
        ["is_returning"] = IsReturning,
    };

    /// <summary>Null if it can't be read, as in saves from when goods travelled without anybody.</summary>
    public static TripState? Import(Variant data)
    {
        if (data.VariantType != Variant.Type.Dictionary)
            return null;
        Godot.Collections.Dictionary trip = data.AsGodotDictionary();
        return trip.ContainsKey("carrier")
            ? new TripState(
                trip.GetValueOrDefault("home", 0),
                trip.GetValueOrDefault("to", 0),
                trip.GetValueOrDefault("carrier", 0),
                trip.GetValueOrDefault("seconds_each_way", 0.0),
                trip.GetValueOrDefault("seconds", 0.0),
                trip.GetValueOrDefault("is_returning", false))
            : null;
    }
}

/// <summary>What a save keeps about the goods between towns.</summary>
public sealed record ShipmentsState(int DeliveredCount, IReadOnlyList<TripState> Trips)
{
    public Godot.Collections.Dictionary Export() => new()
    {
        ["delivered"] = DeliveredCount,
        ["list"] = new Godot.Collections.Array(Trips.Select(trip => (Variant)trip.Export())),
    };

    public static ShipmentsState Import(Godot.Collections.Dictionary data) => new(
        data.GetValueOrDefault("delivered", 0),
        data.GetValueOrDefault("list", new Godot.Collections.Array()).Select(TripState.Import).OfType<TripState>().ToList());
}
