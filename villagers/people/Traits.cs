using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>Every trait of the game.</summary>
public class Traits(IReadOnlyList<Trait> traits)
{
    private const string DataDir = "res://villagers/people/data";

    public IReadOnlyList<Trait> All => traits;

    public Trait Ordinary => traits.First(trait => trait.Kind == TraitKind.Ordinary);

    /// <summary>Null if there's no such trait.</summary>
    public Trait? Find(string? id) => traits.FirstOrDefault(trait => trait.Id == id);

    public static Traits Load() => new(DataFolder.Load<Trait>(DataDir));
}
