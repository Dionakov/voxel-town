using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class RecipeCatalogTest
{
    [TestCase]
    public void RecipesNameItemsAndStationsThatExist()
    {
        string[] blockKeys = BlockRegistry.BlockTypes.Select(type => type.Key.ToString()).ToArray();
        foreach (Recipe recipe in RecipeCatalog.Load().All)
        {
            AssertThat(TestContent.Items.Find(recipe.OutputItemId)).AppendFailureMessage(recipe.Id).IsNotNull();
            AssertThat(recipe.Ingredients.Length).AppendFailureMessage(recipe.Id).IsGreater(0);
            foreach (Ingredient ingredient in recipe.Ingredients)
            {
                AssertThat(TestContent.Items.Find(ingredient.ItemId)).AppendFailureMessage($"{recipe.Id}: {ingredient.ItemId}").IsNotNull();
            }
            AssertThat(recipe.Station.IsEmpty || blockKeys.Contains(recipe.Station.ToString())).AppendFailureMessage($"{recipe.Id}: {recipe.Station}").IsTrue();
        }
    }

    [TestCase]
    public void ABetterRecipeMakesTheSameAtTheSamePlace()
    {
        IReadOnlyList<Recipe> better = RecipeCatalog.Load().Better;
        AssertThat(better.Count).IsGreater(0);
        foreach (Recipe recipe in better)
        {
            AssertThat(recipe.OutputItemId).AppendFailureMessage(recipe.Id).IsEqual(recipe.Improves!.OutputItemId);
            AssertThat(recipe.Station).AppendFailureMessage(recipe.Id).IsEqual(recipe.Improves.Station);
        }
    }
}
