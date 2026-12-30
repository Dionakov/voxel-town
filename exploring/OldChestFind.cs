using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>What the player gets from an old chest.</summary>
/// <param name="Plans">A better recipe. Null if the player already knows them all.</param>
/// <param name="Map">Where the old map leads. Null if there is no map.</param>
public sealed record OldChestFind(IReadOnlyList<ItemStack> Goods, Recipe? Plans, MapMark? Map)
{
    /// <summary>For example "Old plans: 3 bread from 1 flour. Usually 2 from 1 flour". Empty if there are no plans.</summary>
    public string DescribePlans(ItemCatalog items)
    {
        if (Plans == null)
            return "";
        Recipe usual = Plans.Improves!;
        string name = items.Get(Plans.OutputItemId).DisplayName.ToLower();
        return $"Old plans! {Plans.OutputCount} {name} from {ListIngredients(Plans)}. Usually it's {usual.OutputCount} from {ListIngredients(usual)}";

        string ListIngredients(Recipe recipe) =>
            string.Join(" and ", recipe.Ingredients.Select(ingredient => $"{ingredient.Count} {items.Get(ingredient.ItemId).DisplayName.ToLower()}"));
    }
}
