using Godot;

namespace VoxelTown;

/// <summary>What a save keeps about one villager.</summary>
/// <param name="WalkedDistanceTotal">How many meters the villager has walked since they came.</param>
/// <param name="Destination">Where the villager is walking to. Null if they stand still.</param>
/// <param name="Person">Null for a new villager whose name, trait and skin are still to be chosen.</param>
/// <param name="Bed">The position of their bed. Null for a villager without a home.</param>
/// <param name="Worker">Null for a new villager.</param>
public readonly record struct VillagerState(Vector3I Cell, Vector3I StrollCenter, double WalkedDistanceTotal, Vector3I? Destination = null, Person? Person = null, Vector3I? Bed = null, WorkerState? Worker = null)
{
    public Godot.Collections.Dictionary Export()
    {
        Godot.Collections.Dictionary data = new() { ["cell"] = SavedCells.Export(Cell), ["stroll_center"] = SavedCells.Export(StrollCenter), ["walked_distance_total"] = WalkedDistanceTotal };
        if (Destination != null)
        {
            data["destination"] = SavedCells.Export(Destination.Value);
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
            Person.Import(villager.GetValueOrDefault("person")),
            SavedCells.Import(villager.GetValueOrDefault("bed")),
            WorkerState.Import(villager.GetValueOrDefault("worker")));
    }
}
