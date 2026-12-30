using System;
using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>Sorts the items into a few groups, such as food or tools, to choose many of them at once.</summary>
public class ItemGroups
{
    private const string Food = "Food";
    private const string RawMaterials = "Raw materials";

    private readonly IReadOnlyList<Recipe> _recipes;

    /// <summary>The items of each group, sorted by name. Every item is in one group.</summary>
    public IReadOnlyList<(string Name, IReadOnlyList<ItemDefinition> Items)> All { get; }

    public ItemGroups(ItemCatalog items, IReadOnlyList<Recipe> recipes)
    {
        _recipes = recipes;
        ILookup<string, ItemDefinition> itemsByGroup = items.All.OrderBy(item => item.DisplayName).ToLookup(item => FindGroup(item, items));
        All = new[] { Food, RawMaterials }
            .Concat(Enum.GetNames<RecipeCategory>())
            .Select(name => (name, (IReadOnlyList<ItemDefinition>)itemsByGroup[name].ToList()))
            .ToList();
    }

    private string FindGroup(ItemDefinition item, ItemCatalog items)
    {
        if (IsForFood(item, items))
            return Food;
        return _recipes.FirstOrDefault(recipe => recipe.OutputItemId == item.Id)?.Category.ToString() ?? RawMaterials;
    }

    /// <summary>Whether people eat it, or something made from it, as for wheat.</summary>
    private bool IsForFood(ItemDefinition item, ItemCatalog items) => item.Food > 0.0 || _recipes
        .Where(recipe => recipe.Ingredients.Any(ingredient => ingredient.ItemId == item.Id))
        .Any(recipe => IsForFood(items.Get(recipe.OutputItemId), items));
}
