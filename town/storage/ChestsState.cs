using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>What a save keeps about the chests: their contents, by position.</summary>
public sealed record ChestsState(IReadOnlyDictionary<Vector3I, IReadOnlyList<SavedStack>> Contents)
{
    public Godot.Collections.Dictionary Export() => new()
    {
        ["list"] = new Godot.Collections.Array(Contents.Select(chest => (Variant)new Godot.Collections.Dictionary
        {
            ["cell"] = SavedCells.Export(chest.Key),
            ["items"] = new Godot.Collections.Array(chest.Value.Select(SavedStack.Export)),
        })),
    };

    public static ChestsState Import(Godot.Collections.Dictionary data)
    {
        Dictionary<Vector3I, IReadOnlyList<SavedStack>> contents = [];
        foreach (Variant saved in data.GetValueOrDefault("list", new Godot.Collections.Array()))
        {
            if (saved.VariantType == Variant.Type.Dictionary
                && SavedCells.Import(saved.AsGodotDictionary().GetValueOrDefault("cell")) is Vector3I cell)
            {
                contents[cell] = saved.AsGodotDictionary().GetValueOrDefault("items", new Godot.Collections.Array())
                    .Select(SavedStack.Import).OfType<SavedStack>().ToList();
            }
        }
        return new ChestsState(contents);
    }
}
