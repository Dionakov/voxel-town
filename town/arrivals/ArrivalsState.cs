using System.Collections.Generic;

namespace VoxelTown;

/// <summary>What a save keeps about the groups who ask to join.</summary>
public sealed record ArrivalsState(double SecondsToNext, IReadOnlyList<Person> Group);
