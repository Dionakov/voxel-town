using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>What one hour of the production log holds in a save, by the id of the items.</summary>
public sealed record SavedHour(IReadOnlyDictionary<StringName, int> Made, IReadOnlyDictionary<StringName, int> Used)
{
    public static readonly SavedHour Empty = new(new Dictionary<StringName, int>(), new Dictionary<StringName, int>());

    public static Variant Export(SavedHour hour) => new Godot.Collections.Array { SavedCounts.Export(hour.Made), SavedCounts.Export(hour.Used) };

    /// <summary>Empty if it's unreadable.</summary>
    public static SavedHour Import(Variant saved) =>
        saved.VariantType == Variant.Type.Array && saved.AsGodotArray() is [var made, var used]
            ? new SavedHour(SavedCounts.Import(made), SavedCounts.Import(used))
            : Empty;
}
