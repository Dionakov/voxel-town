using System.Collections.Generic;
using Godot;

namespace VoxelTown;

public static class CollectionExtensions
{
    /// <summary>Removes and returns the first element.</summary>
    public static T PopFront<T>(this List<T> list)
    {
        T first = list[0];
        list.RemoveAt(0);
        return first;
    }

    /// <summary>For parsed JSON and saved data, where a key may be missing. Numbers convert to T.</summary>
    public static T GetValueOrDefault<[MustBeVariant] T>(this Godot.Collections.Dictionary dictionary, Variant key, T defaultValue) =>
        dictionary.TryGetValue(key, out Variant value) ? value.As<T>() : defaultValue;

    /// <summary>Null (a Variant of type Nil) if the key is missing.</summary>
    public static Variant GetValueOrDefault(this Godot.Collections.Dictionary dictionary, Variant key) =>
        dictionary.TryGetValue(key, out Variant value) ? value : default;
}
