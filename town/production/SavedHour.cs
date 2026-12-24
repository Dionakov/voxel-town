using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>One hour of the production log in a save: how many of each item were made and used, by item id.</summary>
public sealed record SavedHour(IReadOnlyDictionary<StringName, int> Made, IReadOnlyDictionary<StringName, int> Used)
{
    public static readonly SavedHour Empty = new(new Dictionary<StringName, int>(), new Dictionary<StringName, int>());

    public static Variant Export(SavedHour hour) => new Godot.Collections.Array { SavedCounts.Export(hour.Made), SavedCounts.Export(hour.Used) };

    /// <summary>Returns an empty hour if the data can't be read.</summary>
    public static SavedHour Import(Variant saved) =>
        saved.VariantType == Variant.Type.Array && saved.AsGodotArray() is [var made, var used]
            ? new SavedHour(SavedCounts.Import(made), SavedCounts.Import(used))
            : Empty;
}
