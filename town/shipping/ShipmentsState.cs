using System.Collections.Generic;

namespace VoxelTown;

/// <summary>One trip in a save. The goods themselves are saved in the load of the carrier.</summary>
/// <param name="HomeIndex">The index of the carrier's town in the list of towns.</param>
/// <param name="DestinationIndex">The index of the destination in the list of towns.</param>
/// <param name="CarrierIndex">The index of the carrier among the villagers of their town.</param>
public sealed record TripState(int HomeIndex, int DestinationIndex, int CarrierIndex, double SecondsLeft, bool IsReturning);

/// <summary>What a save keeps about the goods that travel between towns.</summary>
public sealed record ShipmentsState(int DeliveredCount, IReadOnlyList<TripState> Trips);
