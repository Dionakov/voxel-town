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
    /// <summary>For the same result. The first one with its ingredients in a chest is used.</summary>
    [Export]
    public Recipe[] Recipes { get; set; } = [];

    public override bool IsUnlocked(Func<Recipe, bool> isRecipeUnlocked) => Recipes.Any(isRecipeUnlocked);

    public override ErrandChoice FindErrand(Worker worker, TownWork work, Vector3I chest)
    {
        if (work.FindStation(worker, Station) is not Vector3I station)
            return ErrandChoice.None(work.ExplainNoStation(worker, Station));
        foreach (Recipe recipe in Recipes)
        {
            if (work.Chests.FindNearest(worker.Walker.Cell, (position, content) => !worker.OutOfReach.Contains(position) && CountBatches(recipe, work.Items, content.CountOf) > 0) is Vector3I source)
                return new Errand($"Making {Name.ToLower()}", station, Craft(worker, work, recipe, source, station));
        }
        string missing = string.Join(" and ", Recipes[0].Ingredients.Select(ingredient => work.Items.Get(ingredient.ItemId).DisplayName.ToLower()));
        return ErrandChoice.None($"No {missing} in the chests");
    }

    private IEnumerable<Step> Craft(Worker worker, TownWork work, Recipe recipe, Vector3I source, Vector3I station)
    {
        yield return new GoStep(source, work.ListCellsAround(source, worker.Walker.Cell));
        if (work.Chests.Find(source) is not Chest chest)
            yield break;
        // At least one batch, even for somebody who carries little.
        int batches = Math.Min(CountBatches(recipe, work.Items, chest.CountOf), Math.Max(worker.Load.Capacity / recipe.Ingredients.Sum(ingredient => ingredient.Count), 1));
        MoveIngredients(recipe, batches, work.Items, (item, count) => worker.Load.Add(item, chest.Take(item, count)));
        yield return new GoStep(station, work.ListCellsAround(station, worker.Walker.Cell));
        for (int batch = 0; batch < batches; batch++)
        {
            yield return new WorkStep(station, recipe.Seconds / worker.GetToolSpeed(ToolKind) / work.Machines.GetSpeedRatio(station, Station));
            MoveIngredients(recipe, 1, work.Items, (item, count) =>
            {
                worker.Load.Remove(item, count);
                work.Production.AddUsed(item.Id, count);
            });
            worker.Load.Add(work.Items.Get(recipe.OutputItemId), recipe.OutputCount);
            work.Production.AddMade(recipe.OutputItemId, recipe.OutputCount);
        }
    }

    private static int CountBatches(Recipe recipe, ItemCatalog items, Func<ItemDefinition, int> countOf) =>
        recipe.Ingredients.Min(ingredient => countOf(items.Get(ingredient.ItemId)) / ingredient.Count);

    private static void MoveIngredients(Recipe recipe, int batches, ItemCatalog items, Action<ItemDefinition, int> move)
    {
        foreach (Ingredient ingredient in recipe.Ingredients)
        {
            move(items.Get(ingredient.ItemId), ingredient.Count * batches);
        }
    }
}
