using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Converts numbers of items, by item id, to and from the format of the save file.</summary>
public static class SavedCounts
{
    public static Godot.Collections.Dictionary Export(IReadOnlyDictionary<StringName, int> counts)
    {
        Godot.Collections.Dictionary data = [];
        foreach ((StringName itemId, int count) in counts)
        {
            data[itemId.ToString()] = count;
        }
        return data;
    }

    /// <summary>Leaves out the entries that can't be read.</summary>
    public static Dictionary<StringName, int> Import(Variant saved) =>
        saved.VariantType != Variant.Type.Dictionary ? [] : saved.AsGodotDictionary()
            .Where(entry => entry.Value.IsNumber())
            .ToDictionary(entry => new StringName(entry.Key.AsString()), entry => entry.Value.AsInt32());
}
