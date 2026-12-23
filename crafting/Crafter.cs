using System;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Crafting from the player's bag, at once.</summary>
/// <param name="isStationInReach">Told the key of a block.</param>
public class Crafter(Inventory inventory, ItemCatalog items, Func<StringName, bool> isStationInReach)
{
    public bool IsStationInReach(Recipe recipe) => recipe.Station.IsEmpty || isStationInReach(recipe.Station);

    public bool HasIngredients(Recipe recipe, int times = 1) =>
        recipe.Ingredients.All(ingredient => inventory.CountOf(items.Get(ingredient.ItemId)) >= ingredient.Count * times);

    public bool CanCraft(Recipe recipe, int times = 1) =>
        IsStationInReach(recipe) && HasIngredients(recipe, times) && inventory.HasRoomFor(items.Get(recipe.OutputItemId), recipe.OutputCount * times);

    /// <summary>Returns false, and changes nothing, when it can't be crafted that many times.</summary>
    public bool Craft(Recipe recipe, int times = 1)
    {
        if (!CanCraft(recipe, times))
            return false;
        foreach (Ingredient ingredient in recipe.Ingredients)
        {
            inventory.Remove(items.Get(ingredient.ItemId), ingredient.Count * times);
        }
        inventory.Add(items.Get(recipe.OutputItemId), recipe.OutputCount * times);
        return true;
    }
}
