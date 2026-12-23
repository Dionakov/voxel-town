using System;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Crafting from the player's bag, at once.</summary>
/// <param name="isStationInReach">Told the key of a block.</param>
public class Crafter(Inventory inventory, ItemCatalog items, Func<StringName, bool> isStationInReach)
{
    public bool IsStationInReach(Recipe recipe) => recipe.Station.IsEmpty || isStationInReach(recipe.Station);

    public bool HasIngredients(Recipe recipe) =>
        recipe.Ingredients.All(ingredient => inventory.CountOf(items.Get(ingredient.ItemId)) >= ingredient.Count);

    public bool CanCraft(Recipe recipe) =>
        IsStationInReach(recipe) && HasIngredients(recipe) && inventory.HasRoomFor(items.Get(recipe.OutputItemId), recipe.OutputCount);

    /// <summary>Returns false, and changes nothing, when it can't be crafted.</summary>
    public bool Craft(Recipe recipe)
    {
        if (!CanCraft(recipe))
            return false;
        foreach (Ingredient ingredient in recipe.Ingredients)
        {
            inventory.Remove(items.Get(ingredient.ItemId), ingredient.Count);
        }
        inventory.Add(items.Get(recipe.OutputItemId), recipe.OutputCount);
        return true;
    }
}
