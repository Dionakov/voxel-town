using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>What a town remembers about one past day.</summary>
/// <param name="Made">How many of each item were made, by item id.</param>
public sealed record TownDay(int Villagers, IReadOnlyDictionary<StringName, int> Made);
