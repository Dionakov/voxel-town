using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>What is remembered of one day of a town.</summary>
/// <param name="Made">By the id of the items. What merchants earned counts as made.</param>
public sealed record TownDay(int Villagers, IReadOnlyDictionary<StringName, int> Made)
{
    public static Variant Export(TownDay day) => new Godot.Collections.Array { day.Villagers, SavedCounts.Export(day.Made) };

    /// <summary>Null if it's unreadable.</summary>
    public static TownDay? Import(Variant saved) =>
        saved.VariantType == Variant.Type.Array && saved.AsGodotArray() is [var villagers, var made] && villagers.IsNumber()
            ? new TownDay(villagers.AsInt32(), SavedCounts.Import(made))
            : null;
}
