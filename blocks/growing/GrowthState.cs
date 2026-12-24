using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>What a save keeps about growing plants.</summary>
public sealed record GrowthState(IReadOnlyDictionary<Vector3I, double> SecondsLeft)
{
    public Godot.Collections.Dictionary Export() => new()
    {
        ["plants"] = new Godot.Collections.Array(SecondsLeft.Select(plant => (Variant)new Godot.Collections.Dictionary
        {
            ["cell"] = SavedCells.Export(plant.Key),
            ["seconds_left"] = plant.Value,
        })),
    };

    /// <summary>Leaves out the plants whose data can't be read. They stay at their current stage.</summary>
    public static GrowthState Import(Godot.Collections.Dictionary data)
    {
        Dictionary<Vector3I, double> secondsLeft = [];
        foreach (Variant plant in data.GetValueOrDefault("plants", new Godot.Collections.Array()))
        {
            if (plant.VariantType == Variant.Type.Dictionary
                && SavedCells.Import(plant.AsGodotDictionary().GetValueOrDefault("cell")) is Vector3I cell)
            {
                secondsLeft[cell] = plant.AsGodotDictionary().GetValueOrDefault("seconds_left", 0.0);
            }
        }
        return new GrowthState(secondsLeft);
    }
}
