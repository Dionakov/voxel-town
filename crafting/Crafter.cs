using System;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Crafts items from what is in the player's bag, without delay.</summary>
/// <param name="isStationInReach">Whether the player is close enough to a station, given the key of its block.</param>
public class Crafter(Inventory inventory, ItemCatalog items, Func<StringName, bool> isStationInReach)
{
    public bool IsStationInReach(Recipe recipe) => recipe.Station.IsEmpty || isStationInReach(recipe.Station);

    private bool HasIngredients(Recipe recipe, int times = 1) =>
        recipe.Ingredients.All(ingredient => inventory.CountOf(items.Get(ingredient.ItemId)) >= ingredient.Count * times);

    public bool CanCraft(Recipe recipe, int times = 1) =>
        IsStationInReach(recipe) && HasIngredients(recipe, times) && inventory.HasRoomFor(items.Get(recipe.OutputItemId), recipe.OutputCount * times);

    /// <summary>Returns false, and changes nothing, if the ingredients or the station are missing for that many crafts.</summary>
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
