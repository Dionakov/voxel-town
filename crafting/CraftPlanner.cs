using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Finds what to craft first when an ingredient of a recipe is missing, for example planks for a door.
/// </summary>
/// <param name="recipes">All the recipes, in the order in which to try them.</param>
/// <param name="canUse">Whether the player knows a recipe and is close enough to its station.</param>
public class CraftPlanner(IReadOnlyList<Recipe> recipes, Func<Recipe, bool> canUse)
{
    private sealed record Plan(ImmutableDictionary<StringName, int> Stock, ImmutableList<CraftStep> Steps);

    /// <summary>The crafts to do one after the other. The last one is the recipe itself. Null if something is missing.</summary>
    /// <param name="stock">How many of each item the player has, by the id of the item.</param>
    public IReadOnlyList<CraftStep>? Find(Recipe recipe, int times, ImmutableDictionary<StringName, int> stock) =>
        Add(new Plan(stock, []), recipe, times)?.Steps;

    private Plan? Add(Plan plan, Recipe recipe, int times)
    {
        if (!canUse(recipe))
            return null;
        foreach (Ingredient ingredient in recipe.Ingredients)
        {
            int needed = ingredient.Count * times;
            if (AddMissing(plan, ingredient.ItemId, needed) is not Plan ready)
                return null;
            plan = Change(ready, ingredient.ItemId, -needed);
        }
        return Change(plan with { Steps = plan.Steps.Add(new CraftStep(recipe, times)) }, recipe.OutputItemId, recipe.OutputCount * times);
    }

    /// <summary>Adds the crafts that bring the stock of an item up to a count. Null if it's not possible.</summary>
    private Plan? AddMissing(Plan plan, StringName itemId, int count)
    {
        int missing = count - plan.Stock.GetValueOrDefault(itemId);
        return missing <= 0
            ? plan
            : recipes
                .Where(recipe => recipe.OutputItemId == itemId)
                .Select(recipe => Add(plan, recipe, recipe.CountBatchesFor(missing)))
                .FirstOrDefault(found => found != null);
    }

    private static Plan Change(Plan plan, StringName itemId, int change) =>
        plan with { Stock = plan.Stock.SetItem(itemId, plan.Stock.GetValueOrDefault(itemId) + change) };
}

/// <summary>A recipe to use a number of times.</summary>
public readonly record struct CraftStep(Recipe Recipe, int Times);
