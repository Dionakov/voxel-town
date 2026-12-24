using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Converts cells to and from the format of save files: [x, y, z].</summary>
public static class SavedCells
{
    public static Godot.Collections.Array Export(Vector3I cell) => [cell.X, cell.Y, cell.Z];

    /// <summary>Returns null if the data isn't a cell. All the numbers in JSON are floats.</summary>
    public static Vector3I? Import(Variant data)
    {
        if (data.VariantType != Variant.Type.Array)
            return null;
        Godot.Collections.Array numbers = data.AsGodotArray();
        bool isCell = numbers.Count == 3
            && numbers.All(number => number.IsNumber());
        return isCell ? new Vector3I(numbers[0].AsInt32(), numbers[1].AsInt32(), numbers[2].AsInt32()) : null;
    }
}
