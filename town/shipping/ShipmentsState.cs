using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>One trip in a save. The goods themselves are saved in the load of the carrier.</summary>
/// <param name="HomeIndex">The index of the carrier's town in the list of towns.</param>
/// <param name="DestinationIndex">The index of the destination in the list of towns.</param>
/// <param name="CarrierIndex">The index of the carrier among the villagers of their town.</param>
public sealed record TripState(int HomeIndex, int DestinationIndex, int CarrierIndex, double SecondsLeft, bool IsReturning)
{
    public Godot.Collections.Dictionary Export() => new()
    {
        ["home"] = HomeIndex,
        ["to"] = DestinationIndex,
        ["carrier"] = CarrierIndex,
        ["seconds"] = SecondsLeft,
        ["is_returning"] = IsReturning,
    };

    /// <summary>
    /// Null if it can't be read. Saves from before carriers existed have trips without a carrier: those are dropped.
    /// </summary>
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
                trip.GetValueOrDefault("seconds", 0.0),
                trip.GetValueOrDefault("is_returning", false))
            : null;
    }
}

/// <summary>What a save keeps about the goods that travel between towns.</summary>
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
