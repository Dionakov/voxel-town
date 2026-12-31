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
    /// <summary>The key of the block to work at. Villagers need it even for a recipe that the player can craft by hand.</summary>
    [Export]
    public StringName Station { get; set; } = null!;
    /// <summary>
    /// Recipes that give the same item, best one first. Villagers use the first one that is unlocked and whose
    /// ingredients are in the chests.
    /// </summary>
    [Export]
    public Recipe[] Recipes { get; set; } = [];

    public override bool IsUnlocked(Func<Recipe, bool> isRecipeUnlocked) => Recipes.Any(isRecipeUnlocked);

    public override string DescribeTime(Func<Recipe, bool> isRecipeUnlocked) => Recipes.FirstOrDefault(isRecipeUnlocked) is Recipe recipe
        ? $"{recipe.OutputCount} in {Words.FormatSeconds(recipe.Seconds)}"
        : "";

    /// <summary>
    /// Makes what is missing, or at least one GoalStep to be worth the walk. Without this limit, somebody with a cart
    /// would use up all the iron to make many hammers when the town needs one.
    /// </summary>
    public override ErrandChoice FindErrand(Worker worker, TownWork work, Vector3I chest) =>
        FindErrand(worker, work, IsOnlyForSites ? work.Building.CountToMake(work.Items.Get(OutputItemIds[0])) : Math.Max(work.CountMissing(this), GoalStep));

    /// <param name="maxCount">How many items to make at most. The last batch can still give a few more.</param>
    public ErrandChoice FindErrand(Worker worker, TownWork work, int maxCount)
    {
        if (work.FindStation(worker, Station) is not Vector3I station)
            return ErrandChoice.None(work.ExplainNoStation(worker, Station));
        List<Recipe> known = Recipes.Where(work.IsUnlocked).ToList();
        foreach (Recipe recipe in known)
        {
            if (CountBatches(recipe, work.Items, item => work.CountInReach(worker, item)) > 0)
                return new Errand($"Making {Name.ToLower()}", station, Craft(worker, work, recipe, station, maxCount));
        }
        return ErrandChoice.None(ExplainShortage(known.FirstOrDefault() ?? Recipes[0], work, item => work.CountInReach(worker, item)));
    }

    /// <summary>Lists only the ingredients that are missing, so that the player knows which ones to look into.</summary>
    private static string ExplainShortage(Recipe recipe, TownWork work, Func<ItemDefinition, int> countOf)
    {
        List<ItemDefinition> missing = recipe.Ingredients
            .Where(ingredient => countOf(work.Items.Get(ingredient.ItemId)) < ingredient.Count)
            .Select(ingredient => work.Items.Get(ingredient.ItemId))
            .ToList();
        string amount = missing.All(item => countOf(item) == 0) ? "No" : "Not enough";
        return $"{amount} {string.Join(" and ", missing.Select(NameMissing))} in the chests";

        // If the missing item has a stock goal of 0, say so: it is the most common reason, and the player can change it.
        string NameMissing(ItemDefinition item) => work.HasEmptyGoal(item) ? $"{item.DisplayName.ToLower()} (stock goal 0)" : item.DisplayName.ToLower();
    }

    private IEnumerable<Step> Craft(Worker worker, TownWork work, Recipe recipe, Vector3I station, int maxCount)
    {
        // Take the ingredients for at least one batch, even if the villager can't normally carry that many.
        int maxCarried = Math.Max(worker.Load.Capacity / recipe.Ingredients.Sum(ingredient => ingredient.Count), 1);
        int wanted = Math.Min(CountBatches(recipe, work.Items, item => work.CountInReach(worker, item)), Math.Min(maxCarried, recipe.CountBatchesFor(maxCount)));
        using Making.Batch making = work.Building.Making.Start(work.Items.Get(recipe.OutputItemId), wanted * recipe.OutputCount);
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
        making.SetLeft(batches * recipe.OutputCount);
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
            making.SetLeft((batches - batch - 1) * recipe.OutputCount);
            work.AddMade(worker, recipe.OutputItemId, recipe.OutputCount);
            // Baking a whole cart of flour takes longer than a villager can go without food. The rest goes back to a chest.
            if (DailyLife.FindLarder(worker, work) != null)
                yield break;
        }
    }

    private static int CountBatches(Recipe recipe, ItemCatalog items, Func<ItemDefinition, int> countOf) =>
        recipe.Ingredients.Min(ingredient => countOf(items.Get(ingredient.ItemId)) / ingredient.Count);

    /// <summary>
    /// The nearest chest with an ingredient that the villager still needs. Null if they have
    /// everything, or if no chest has the rest.
    /// </summary>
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
