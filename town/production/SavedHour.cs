using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>What one hour of the production log holds in a save, by the id of the items.</summary>
public sealed record SavedHour(IReadOnlyDictionary<StringName, int> Made, IReadOnlyDictionary<StringName, int> Used)
{
    public static readonly SavedHour Empty = new(new Dictionary<StringName, int>(), new Dictionary<StringName, int>());

    public static Variant Export(SavedHour hour) => new Godot.Collections.Array { ExportCounts(hour.Made), ExportCounts(hour.Used) };

    /// <summary>Empty if it's unreadable.</summary>
    public static SavedHour Import(Variant saved) =>
        saved.VariantType == Variant.Type.Array && saved.AsGodotArray() is [var made, var used]
            ? new SavedHour(ImportCounts(made), ImportCounts(used))
            : Empty;

    private static Godot.Collections.Dictionary ExportCounts(IReadOnlyDictionary<StringName, int> counts)
    {
        Godot.Collections.Dictionary data = [];
        foreach ((StringName itemId, int count) in counts)
        {
            data[itemId.ToString()] = count;
        }
        return data;
    }

    private static Dictionary<StringName, int> ImportCounts(Variant saved) =>
        saved.VariantType != Variant.Type.Dictionary ? [] : saved.AsGodotDictionary()
            .Where(entry => entry.Value.IsNumber())
            .ToDictionary(entry => new StringName(entry.Key.AsString()), entry => entry.Value.AsInt32());
}
