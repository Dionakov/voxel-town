using Godot;

namespace VoxelTown;

/// <summary>The identity of a villager, which never changes.</summary>
public sealed record Person(string Name, string TraitId, string SkinName)
{
    public Godot.Collections.Dictionary Export() => new() { ["name"] = Name, ["trait"] = TraitId, ["skin"] = SkinName };

    /// <summary>Null if a part is missing, as in saves from before villagers had names.</summary>
    public static Person? Import(Variant data)
    {
        if (data.VariantType != Variant.Type.Dictionary)
            return null;
        Godot.Collections.Dictionary person = data.AsGodotDictionary();
        return person.GetValueOrDefault("name").Obj is string name
            && person.GetValueOrDefault("trait").Obj is string trait
            && person.GetValueOrDefault("skin").Obj is string skin
                ? new Person(name, trait, skin)
                : null;
    }
}
