using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class CraftingPanelTest
{
    private CraftingPanel _panel = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        RecipeCatalog recipes = RecipeCatalog.Load();
        Inventory inventory = new(TestContent.Items);
        // A stage without recipes hides nothing: a recipe that no stage unlocks is known from the start.
        Progression progression = new([], [], _ => 0);
        Crafter crafter = new(inventory, TestContent.Items, recipes.All, progression.IsUnlocked, station => station == "oven");
        _panel = AutoFree(new CraftingPanel(recipes, crafter, inventory, TestContent.Items, progression));
        _panel.Refresh();
    }

    [TestCase]
    public void OnlyShowsWhatCanBeMadeHere()
    {
        AssertThat(ListShown().Select(recipe => recipe.Station.ToString()).Distinct()).ContainsExactlyInAnyOrder("", "oven");
        Find<CheckButton>().Single().ButtonPressed = true;
        AssertThat(ListShown().Any(recipe => recipe.Station == "anvil")).IsTrue();
    }

    [TestCase]
    public void AStationOnlyShowsItsOwnRecipes()
    {
        _panel.Station = "oven";
        _panel.Refresh();
        AssertThat(ListShown().Select(recipe => recipe.Station.ToString()).Distinct()).ContainsExactly("oven");
    }

    [TestCase]
    public void SeveralCategoriesCanBeChosen()
    {
        Find<CheckButton>().Single().ButtonPressed = true;
        Press("Tools");
        AssertThat(ListShown().All(recipe => recipe.Category == RecipeCategory.Tools)).IsTrue();
        Press("Furniture");
        AssertThat(ListShown().Select(recipe => recipe.Category).Distinct().Count()).IsEqual(2);
    }

    private void Press(string category) => Find<Button>().Single(button => button.Text == category).ButtonPressed = true;

    private Recipe[] ListShown() => Find<RecipeRow>().Where(row => row.Visible).Select(row => row.Recipe).ToArray();

    private IEnumerable<T> Find<T>() => _panel.FindChildren("*", recursive: true, owned: false).OfType<T>();
}
