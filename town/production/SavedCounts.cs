using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>How a save writes numbers of items, by their id.</summary>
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

    /// <summary>Without what is unreadable.</summary>
    public static Dictionary<StringName, int> Import(Variant saved) =>
        saved.VariantType != Variant.Type.Dictionary ? [] : saved.AsGodotDictionary()
            .Where(entry => entry.Value.IsNumber())
            .ToDictionary(entry => new StringName(entry.Key.AsString()), entry => entry.Value.AsInt32());
}
