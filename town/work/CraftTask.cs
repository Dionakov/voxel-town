using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Takes ingredients from a chest and works at a station.</summary>
[Tool]
[GlobalClass]
public partial class CraftTask : WorkTask
{
    /// <summary>The key of the block to work at, even for a recipe that the player makes by hand.</summary>
    [Export]
    public StringName Station { get; set; } = null!;
    /// <summary>For the same result, the best one first. The first one that is unlocked and has its ingredients in a chest is used.</summary>
    [Export]
    public Recipe[] Recipes { get; set; } = [];

    public override bool IsUnlocked(Func<Recipe, bool> isRecipeUnlocked) => Recipes.Any(isRecipeUnlocked);

    public override ErrandChoice FindErrand(Worker worker, TownWork work, Vector3I chest)
    {
        if (work.FindStation(worker, Station) is not Vector3I station)
            return ErrandChoice.None(work.ExplainNoStation(worker, Station));
        List<Recipe> known = Recipes.Where(work.IsUnlocked).ToList();
        foreach (Recipe recipe in known)
        {
            if (CountBatches(recipe, work.Items, item => work.CountInReach(worker, item)) > 0)
                return new Errand($"Making {Name.ToLower()}", station, Craft(worker, work, recipe, station));
        }
        return ErrandChoice.None(ExplainShortage(known.FirstOrDefault() ?? Recipes[0], work, item => work.CountInReach(worker, item)));
    }

    /// <summary>Names only what is missing for that recipe, so that the player knows what to look into.</summary>
    private static string ExplainShortage(Recipe recipe, TownWork work, Func<ItemDefinition, int> countOf)
    {
        List<ItemDefinition> missing = recipe.Ingredients
            .Where(ingredient => countOf(work.Items.Get(ingredient.ItemId)) < ingredient.Count)
            .Select(ingredient => work.Items.Get(ingredient.ItemId))
            .ToList();
        string amount = missing.All(item => countOf(item) == 0) ? "No" : "Not enough";
        return $"{amount} {string.Join(" and ", missing.Select(NameMissing))} in the chests";

        // The most common reason is that the player never asked for it.
        string NameMissing(ItemDefinition item) => work.HasEmptyGoal(item) ? $"{item.DisplayName.ToLower()} (stock goal 0)" : item.DisplayName.ToLower();
    }

    private IEnumerable<Step> Craft(Worker worker, TownWork work, Recipe recipe, Vector3I station)
    {
        // At least one batch, even for somebody who carries little.
        int wanted = Math.Min(CountBatches(recipe, work.Items, item => work.CountInReach(worker, item)), Math.Max(worker.Load.Capacity / recipe.Ingredients.Sum(ingredient => ingredient.Count), 1));
        while (FindChestWithMissing(worker, work, recipe, wanted) is Vector3I source)
        {
            yield return new GoStep(source, work.ListCellsAround(source, worker.Walker.Cell));
            if (work.Chests.Find(source) is Chest chest)
            {
                TakeMissing(worker, work, recipe, wanted, chest);
            }
        }
        int batches = CountBatches(recipe, work.Items, worker.Load.CountOf);
        if (batches == 0)
            yield break;
        yield return new GoStep(station, work.ListCellsAround(station, worker.Walker.Cell));
        for (int batch = 0; batch < batches; batch++)
        {
            yield return new WorkStep(station, recipe.Seconds / worker.GetToolSpeed(ToolKind) / work.Machines.GetSpeedRatio(station, Station));
            foreach (Ingredient ingredient in recipe.Ingredients)
            {
                worker.Load.Remove(work.Items.Get(ingredient.ItemId), ingredient.Count);
                work.Production.AddUsed(ingredient.ItemId, ingredient.Count);
            }
            worker.Load.Add(work.Items.Get(recipe.OutputItemId), recipe.OutputCount);
            work.AddMade(worker, recipe.OutputItemId, recipe.OutputCount);
        }
    }

    private static int CountBatches(Recipe recipe, ItemCatalog items, Func<ItemDefinition, int> countOf) =>
        recipe.Ingredients.Min(ingredient => countOf(items.Get(ingredient.ItemId)) / ingredient.Count);

    /// <summary>The nearest one. Null once the villager has it all, or if the rest is gone.</summary>
    private static Vector3I? FindChestWithMissing(Worker worker, TownWork work, Recipe recipe, int batches)
    {
        List<ItemDefinition> missing = recipe.Ingredients
            .Select(ingredient => (Item: work.Items.Get(ingredient.ItemId), Count: ingredient.Count * batches))
            .Where(wanted => worker.Load.CountOf(wanted.Item) < wanted.Count)
            .Select(wanted => wanted.Item)
            .ToList();
        return work.FindChest(worker, chest => missing.Any(item => chest.CountOf(item) > 0));
    }

    private static void TakeMissing(Worker worker, TownWork work, Recipe recipe, int batches, Chest chest)
    {
        foreach (Ingredient ingredient in recipe.Ingredients)
        {
            ItemDefinition item = work.Items.Get(ingredient.ItemId);
            worker.Load.Add(item, chest.Take(item, ingredient.Count * batches - worker.Load.CountOf(item)));
        }
    }
}
