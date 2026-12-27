using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>What a save keeps about trading.</summary>
public sealed record TradeState(int Toxels, IReadOnlyDictionary<StringName, double> PriceRatios, IReadOnlyList<Person> ForHire);
