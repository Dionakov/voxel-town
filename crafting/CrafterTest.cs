using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class CrafterTest
{
    private static readonly ItemDefinition Log = TestContent.Items.Get("log");
    private static readonly ItemDefinition Planks = TestContent.Items.Get("planks");

    private Inventory _inventory = null!;
    private Crafter _crafter = null!;
    private bool _isBenchInReach;
    private bool _areRecipesUnlocked;

    [BeforeTest]
    public void BeforeTest()
    {
        _isBenchInReach = false;
        _inventory = new Inventory(TestContent.Items);
        _areRecipesUnlocked = true;
        _crafter = new Crafter(_inventory, TestContent.Items, RecipeCatalog.Load().All, _ => _areRecipesUnlocked, station => station == "carpentry_bench" && _isBenchInReach);
    }

    [TestCase]
    public void IngredientsBecomeTheOutput()
    {
        _inventory.Add(Log, 3);
        AssertThat(CraftNow(CreateRecipe(station: ""))).IsTrue();
        AssertThat(_inventory.CountOf(Log)).IsEqual(1);
        AssertThat(_inventory.CountOf(Planks)).IsEqual(4);
        AssertThat(CraftNow(CreateRecipe(station: ""))).IsFalse();
        AssertThat(_inventory.CountOf(Log)).IsEqual(1);
    }

    [TestCase]
    public void SeveralAtOnceOrNone()
    {
        _inventory.Add(Log, 5);
        AssertThat(CraftNow(CreateRecipe(station: ""), times: 3)).IsFalse();
        AssertThat(_inventory.CountOf(Log)).IsEqual(5);
        AssertThat(CraftNow(CreateRecipe(station: ""), times: 2)).IsTrue();
        AssertThat(_inventory.CountOf(Log)).IsEqual(1);
        AssertThat(_inventory.CountOf(Planks)).IsEqual(8);
    }

    [TestCase]
    public void AStationMustBeInReach()
    {
        _inventory.Add(Log, 2);
        AssertThat(_crafter.CanCraft(CreateRecipe(station: "carpentry_bench"))).IsFalse();
        _isBenchInReach = true;
        AssertThat(_crafter.CanCraft(CreateRecipe(station: "carpentry_bench"))).IsTrue();
    }

    [TestCase]
    public void NothingIsLostInAFullBag()
    {
        _inventory.Add(Log, Log.MaxStack * Inventory.SlotsCount);
        AssertThat(CraftNow(CreateRecipe(station: ""))).IsFalse();
        AssertThat(_inventory.CountOf(Log)).IsEqual(Log.MaxStack * Inventory.SlotsCount);
    }

    [TestCase]
    public void MissingPlanksAreMadeFirst()
    {
        Recipe chair = Find("chair");
        ItemDefinition output = TestContent.Items.Get("chair");
        _isBenchInReach = true;
        _inventory.Add(Log, 1);
        AssertThat(CraftNow(chair)).IsTrue();
        AssertThat(_inventory.CountOf(output)).IsEqual(1);
        AssertThat(_inventory.CountOf(Log)).IsEqual(0);
        AssertThat(_inventory.CountOf(Planks)).IsEqual(8 - chair.Ingredients[0].Count);
    }

    [TestCase]
    public void AnIngredientIsOnlyMadeFirstWhenThePlayerCanMakeIt()
    {
        _inventory.Add(Log, 1);
        AssertThat(CraftNow(Find("chair"))).AppendFailureMessage("without the bench").IsFalse();
        _isBenchInReach = true;
        _areRecipesUnlocked = false;
        AssertThat(CraftNow(Find("chair"))).AppendFailureMessage("without the recipe").IsFalse();
        AssertThat(_inventory.CountOf(Log)).IsEqual(1);
    }

    [TestCase]
    public void TwoIngredientsNeverCountOnTheSameItems()
    {
        // The only log becomes the planks, so it is missing as a log.
        Recipe two = TestContent.Keep(new Recipe
        {
            OutputItemId = "door",
            Ingredients = [new Ingredient { ItemId = "planks", Count = 4 }, new Ingredient { ItemId = "log", Count = 1 }],
        });
        _inventory.Add(Log, 1);
        AssertThat(_crafter.CanCraft(two)).IsFalse();
        _inventory.Add(Log, 1);
        AssertThat(_crafter.CanCraft(two)).IsTrue();
    }

    [TestCase]
    public void EveryRecipeOfTheGameCanBePlannedFromAnEmptyBag()
    {
        // Recipes that need each other would never end here.
        CraftPlanner planner = new(RecipeCatalog.Load().All, _ => true);
        AssertThat(RecipeCatalog.Load().All.All(recipe => planner.Find(recipe, 1, []) == null)).IsTrue();
    }

    [TestCase]
    public void CraftingTakesTheTimeOfTheRecipe()
    {
        Recipe planks = Find("planks");
        _inventory.Add(Log, 3);
        AssertThat(_crafter.Craft(planks, times: 2)).IsTrue();
        _crafter.Tick(planks.Seconds * 0.5);
        AssertThat(_crafter.Progress).IsEqualApprox(0.5, 0.01);
        AssertThat(_inventory.CountOf(Planks)).IsEqual(0);
        _crafter.Tick(planks.Seconds);
        AssertThat(_inventory.CountOf(Planks)).IsEqual(planks.OutputCount);
        AssertThat(_inventory.CountOf(Log)).IsEqual(2);
        _crafter.Cancel(_crafter.Orders[0]);
        _crafter.Tick(100.0);
        AssertThat(_inventory.CountOf(Log)).IsEqual(2);
        AssertThat(_crafter.Status).IsNull();
    }

    [TestCase]
    public void AnOrderWaitsForTheOneBefore()
    {
        _isBenchInReach = true;
        _inventory.Add(Log, 2);
        _crafter.Craft(Find("chair"));
        _crafter.Craft(Find("chair"));
        _crafter.Tick(100.0);
        AssertThat(_inventory.CountOf(TestContent.Items.Get("chair"))).IsEqual(2);
    }

    [TestCase]
    public void OneOrderCanBeCanceledWithoutTheOthers()
    {
        _isBenchInReach = true;
        _inventory.Add(Log, 3);
        _crafter.Craft(Find("planks"), times: 2);
        _crafter.Craft(Find("chair"));
        _crafter.Craft(Find("door"));
        _crafter.Tick(Find("planks").Seconds);
        AssertThat(_crafter.Orders.Select(order => order.TimesLeft)).ContainsExactly(1, 1, 1);
        _crafter.Cancel(_crafter.Orders[1]);
        _crafter.Cancel(_crafter.Orders[0]);
        AssertThat(_crafter.Orders.Select(order => order.Recipe.Id)).ContainsExactly("door");
        _crafter.Tick(1000.0);
        AssertThat(_crafter.Orders).IsEmpty();
        AssertThat(_inventory.CountOf(TestContent.Items.Get("door"))).IsEqual(1);
        AssertThat(_inventory.CountOf(TestContent.Items.Get("chair"))).IsEqual(0);
        AssertThat(_inventory.CountOf(Log)).IsEqual(2);
    }

    [TestCase]
    public void CraftingStopsWhenThePlayerWalksAway()
    {
        string? said = null;
        _crafter.Said += text => said = text;
        _isBenchInReach = true;
        _inventory.Add(Planks, 4);
        _crafter.Craft(Find("chair"));
        _crafter.Tick(0.1);
        _isBenchInReach = false;
        _crafter.Tick(100.0);
        AssertThat(said).IsEqual("Crafting stopped: stay next to the carpentry bench");
        AssertThat(_inventory.CountOf(Planks)).IsEqual(4);
    }

    /// <summary>Crafts and waits until everything is made.</summary>
    private bool CraftNow(Recipe recipe, int times = 1)
    {
        bool isPossible = _crafter.Craft(recipe, times);
        _crafter.Tick(1000.0);
        return isPossible;
    }

    private static Recipe Find(string id) => RecipeCatalog.Load().All.Single(recipe => recipe.Id == id);

    private static Recipe CreateRecipe(StringName station) => TestContent.Keep(new Recipe
    {
        OutputItemId = "planks",
        OutputCount = 4,
        Ingredients = [new Ingredient { ItemId = "log", Count = 2 }],
        Station = station,
    });
}
