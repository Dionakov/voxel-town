using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>What a save keeps about one villager.</summary>
/// <param name="Destination">Null when there is nowhere to go.</param>
/// <param name="SkinName">Null for a new villager, and in saves from before there were skins.</param>
public readonly record struct VillagerState(Vector3I Cell, Vector3I StrollCenter, Vector3I? Destination = null, string? SkinName = null)
{
    public Godot.Collections.Dictionary Export()
    {
        Godot.Collections.Dictionary data = new() { ["cell"] = ExportCell(Cell), ["stroll_center"] = ExportCell(StrollCenter) };
        if (Destination != null)
        {
            data["destination"] = ExportCell(Destination.Value);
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
        if (ImportCell(villager.GetValueOrDefault("cell")) is not Vector3I cell)
            return null;
        return new VillagerState(
            cell,
            ImportCell(villager.GetValueOrDefault("stroll_center")) ?? cell,
            ImportCell(villager.GetValueOrDefault("destination")),
            ImportName(villager.GetValueOrDefault("skin")));
    }

    private static Godot.Collections.Array ExportCell(Vector3I cell) => [cell.X, cell.Y, cell.Z];

    private static string? ImportName(Variant data) => data.VariantType == Variant.Type.String ? data.AsString() : null;

    /// <summary>JSON numbers are all floats.</summary>
    private static Vector3I? ImportCell(Variant data)
    {
        if (data.VariantType != Variant.Type.Array)
            return null;
        Godot.Collections.Array numbers = data.AsGodotArray();
        bool isCell = numbers.Count == 3
            && numbers.All(number => number.IsNumber());
        return isCell ? new Vector3I(numbers[0].AsInt32(), numbers[1].AsInt32(), numbers[2].AsInt32()) : null;
    }
}
