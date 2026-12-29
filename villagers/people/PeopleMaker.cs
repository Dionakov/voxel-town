using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>Creates new people with a random name, trait and skin.</summary>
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

    /// <param name="takenNames">The names to avoid. One of them is only used if no other name is left.</param>
    public Person Make(TraitKind kind, IEnumerable<string> takenNames)
    {
        string[] freeNames = Names.Except(takenNames).ToArray();
        return new Person(
            Pick(freeNames.Length > 0 ? freeNames : Names),
            Pick(traits.All.Where(trait => trait.Kind == kind).ToArray()).Id,
            skins.Pick(random.NextInt(0, skins.Count - 1)).Name);
    }

    public TraitKind GetKind(Person person) => (traits.Find(person.TraitId) ?? traits.Ordinary).Kind;

    private T Pick<T>(IReadOnlyList<T> choices) => choices[random.NextInt(0, choices.Count - 1)];
}
