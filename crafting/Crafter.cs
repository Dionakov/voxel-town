using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Godot;

namespace VoxelTown;

/// <summary>
/// Crafts items from what is in the player's bag, without delay. It makes the missing ingredients first, if the bag
/// holds enough for them.
/// </summary>
/// <param name="recipes">All the recipes, in the order in which to try them for a missing ingredient.</param>
/// <param name="isUnlocked">Whether the player knows a recipe.</param>
/// <param name="isStationInReach">Whether the player is close enough to a station, given the key of its block.</param>
public class Crafter(
    Inventory inventory,
    ItemCatalog items,
    IReadOnlyList<Recipe> recipes,
    Func<Recipe, bool> isUnlocked,
    Func<StringName, bool> isStationInReach)
{
    private CraftPlanner Planner => new(recipes, recipe => isUnlocked(recipe) && IsStationInReach(recipe));

    public bool IsStationInReach(Recipe recipe) => recipe.Station.IsEmpty || isStationInReach(recipe.Station);

    public bool CanCraft(Recipe recipe, int times = 1) => Plan(recipe, times) != null;

    /// <summary>
    /// The crafts to do one after the other, the last one being the recipe itself. Null if the ingredients, the station
    /// or the room in the bag are missing.
    /// </summary>
    private IReadOnlyList<CraftStep>? Plan(Recipe recipe, int times = 1) =>
        inventory.HasRoomFor(items.Get(recipe.OutputItemId), recipe.OutputCount * times)
            ? Planner.Find(recipe, times, inventory.ListItems().ToImmutableDictionary(item => item.Id, inventory.CountOf))
            : null;

    /// <summary>
    /// Returns false, and changes nothing, if the recipe can't be made that many times. If the bag gets full on the
    /// way, it keeps what was made so far.
    /// </summary>
    public bool Craft(Recipe recipe, int times = 1)
    {
        if (Plan(recipe, times) is not IReadOnlyList<CraftStep> steps)
            return false;
        foreach (CraftStep step in steps)
        {
            if (!inventory.HasRoomFor(items.Get(step.Recipe.OutputItemId), step.Recipe.OutputCount * step.Times))
                break;
            Do(step);
        }
        return true;
    }

    private void Do(CraftStep step)
    {
        foreach (Ingredient ingredient in step.Recipe.Ingredients)
        {
            inventory.Remove(items.Get(ingredient.ItemId), ingredient.Count * step.Times);
        }
        inventory.Add(items.Get(step.Recipe.OutputItemId), step.Recipe.OutputCount * step.Times);
    }
}
