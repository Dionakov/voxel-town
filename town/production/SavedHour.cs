using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>One hour of the production log in a save: how many of each item were made and used, by item id.</summary>
public sealed record SavedHour(IReadOnlyDictionary<StringName, int> Made, IReadOnlyDictionary<StringName, int> Used)
{
    public static readonly SavedHour Empty = new(new Dictionary<StringName, int>(), new Dictionary<StringName, int>());
}
