using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>Makes up new people.</summary>
public class PeopleMaker(Traits traits, VillagerSkins skins, SeededRandom random)
{
    private static readonly string[] Names =
    [
        "Ada", "Alba", "Anouk", "Basil", "Bruno", "Celia", "Clem", "Dario", "Edda", "Elio", "Enzo", "Faye",
        "Flora", "Gaspard", "Greta", "Hugo", "Ida", "Ines", "Ivo", "Jonas", "Juno", "Kira", "Leon", "Lila",
        "Lou", "Mabel", "Marius", "Milo", "Nadia", "Nils", "Noor", "Odile", "Oscar", "Otto", "Paloma", "Pia",
        "Quentin", "Remy", "Rosa", "Sacha", "Selma", "Silas", "Tess", "Theo", "Ulla", "Vera", "Wanda", "Yann",
        "Zelie", "Zeno",
    ];

    /// <param name="takenNames">Used again only when there's no other name left.</param>
    public Person Make(TraitKind kind, IEnumerable<string> takenNames)
    {
        string[] freeNames = Names.Except(takenNames).ToArray();
        return new Person(
            Pick(freeNames.Length > 0 ? freeNames : Names),
            Pick(traits.All.Where(trait => trait.Kind == kind).ToArray()).Id,
            skins.Pick(random.NextInt(0, skins.Count - 1)).Name);
    }

    private T Pick<T>(IReadOnlyList<T> choices) => choices[random.NextInt(0, choices.Count - 1)];
}
