using Godot;

namespace VoxelTown;

/// <summary>What a save keeps about one villager.</summary>
/// <param name="WalkedDistanceTotal">The total distance in meters that the villagers walked so far.</param>
/// <param name="Destination">Where the villager is walking to. Null if they stand still.</param>
/// <param name="SkinName">The skin of a villager in saves from before villagers had names. Newer saves have it in Person.</param>
/// <param name="Person">Null in saves from before villagers had names.</param>
/// <param name="Bed">The position of their bed. Null for a villager without a home.</param>
/// <param name="Worker">Null for a new villager, and in saves from before villagers could work.</param>
public readonly record struct VillagerState(Vector3I Cell, Vector3I StrollCenter, double WalkedDistanceTotal, Vector3I? Destination = null, string? SkinName = null, Person? Person = null, Vector3I? Bed = null, WorkerState? Worker = null)
{
    public Godot.Collections.Dictionary Export()
    {
        Godot.Collections.Dictionary data = new() { ["cell"] = SavedCells.Export(Cell), ["stroll_center"] = SavedCells.Export(StrollCenter), ["walked_distance_total"] = WalkedDistanceTotal };
        if (Destination != null)
        {
            data["destination"] = SavedCells.Export(Destination.Value);
        }
        if (SkinName != null)
        {
            data["skin"] = SkinName;
        }
        if (Person != null)
        {
            data["person"] = Person.Export();
        }
        if (Bed != null)
        {
            data["bed"] = SavedCells.Export(Bed.Value);
        }
        if (Worker != null)
        {
            data["worker"] = Worker.Export();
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
            villager.GetValueOrDefault("walked_distance_total", 0.0),
            SavedCells.Import(villager.GetValueOrDefault("destination")),
            ImportName(villager.GetValueOrDefault("skin")),
            Person.Import(villager.GetValueOrDefault("person")),
            SavedCells.Import(villager.GetValueOrDefault("bed")),
            WorkerState.Import(villager.GetValueOrDefault("worker")));
    }

    private static string? ImportName(Variant data) => data.VariantType == Variant.Type.String ? data.AsString() : null;
}
