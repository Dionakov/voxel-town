using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>What was in an old chest.</summary>
/// <param name="Plans">A better recipe. Null once the player knows them all.</param>
public sealed record OldChestFind(IReadOnlyList<ItemStack> Goods, int Toxels, Recipe? Plans)
{
    /// <summary>"The old chest held iron ×5, nails ×12 and 240 Toxels".</summary>
    public string DescribeGoods() =>
        $"The old chest held {string.Join(", ", Goods.Select(stack => $"{stack.Item.DisplayName.ToLower()} ×{stack.Count}"))} and {Toxels} Toxels";

    /// <summary>"Old plans: 3 bread from 1 flour. Usually 2 from 1 flour". Empty without plans.</summary>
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
