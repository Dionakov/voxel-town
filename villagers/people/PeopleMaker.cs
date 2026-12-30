using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>Creates new people with a random name, trait, skin and skills.</summary>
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

    /// <summary>How many newcomers in a hundred have 0, 1, 2, 3 or 4 stars in a job.</summary>
    private static readonly int[] StarChances = [55, 25, 14, 4, 2];

    private readonly IReadOnlyList<string> _trades = StockGoals.ListTrades();

    /// <param name="takenNames">The names to avoid. One of them is only used if no other name is left.</param>
    public Person Make(TraitKind kind, IEnumerable<string> takenNames)
    {
        string[] freeNames = Names.Except(takenNames).ToArray();
        return new Person(
            Pick(freeNames.Length > 0 ? freeNames : Names),
            Pick(traits.All.Where(trait => trait.Kind == kind).ToArray()).Id,
            skins.Pick(random.NextInt(0, skins.Count - 1)).Name,
            _trades.ToDictionary(trade => trade, _ => PickStars()));
    }

    private int PickStars()
    {
        int left = random.NextInt(0, StarChances.Sum() - 1);
        int stars = 0;
        while (left >= StarChances[stars])
        {
            left -= StarChances[stars];
            stars++;
        }
        return stars;
    }

    private T Pick<T>(IReadOnlyList<T> choices) => choices[random.NextInt(0, choices.Count - 1)];
}
