using Godot;

namespace VoxelTown;

/// <summary>What a save keeps about one villager.</summary>
/// <param name="Destination">Null when there is nowhere to go.</param>
/// <param name="SkinName">Null for a new villager, and in saves from before there were skins.</param>
public readonly record struct VillagerState(Vector3I Cell, Vector3I StrollCenter, Vector3I? Destination = null, string? SkinName = null)
{
    public Godot.Collections.Dictionary Export()
    {
        Godot.Collections.Dictionary data = new() { ["cell"] = SavedCells.Export(Cell), ["stroll_center"] = SavedCells.Export(StrollCenter) };
        if (Destination != null)
        {
            data["destination"] = SavedCells.Export(Destination.Value);
        }
        if (SkinName != null)
        {
            data["skin"] = SkinName;
        }
        return data;
    }

    /// <summary>Null if the saved data doesn't say where the villager is.</summary>
    public static VillagerState? Import(Variant data)
    {
        if (data.VariantType != Variant.Type.Dictionary)
            return null;
        Godot.Collections.Dictionary villager = data.AsGodotDictionary();
        if (SavedCells.Import(villager.GetValueOrDefault("cell")) is not Vector3I cell)
            return null;
        return new VillagerState(
            cell,
            SavedCells.Import(villager.GetValueOrDefault("stroll_center")) ?? cell,
            SavedCells.Import(villager.GetValueOrDefault("destination")),
            ImportName(villager.GetValueOrDefault("skin")));
    }

    private static string? ImportName(Variant data) => data.VariantType == Variant.Type.String ? data.AsString() : null;
}
