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

    [BeforeTest]
    public void BeforeTest()
    {
        _isBenchInReach = false;
        _inventory = new Inventory(TestContent.Items);
        _crafter = new Crafter(_inventory, TestContent.Items, station => station == "carpentry_bench" && _isBenchInReach);
    }

    [TestCase]
    public void IngredientsBecomeTheOutput()
    {
        _inventory.Add(Log, 3);
        AssertThat(_crafter.Craft(CreateRecipe(station: ""))).IsTrue();
        AssertThat(_inventory.CountOf(Log)).IsEqual(1);
        AssertThat(_inventory.CountOf(Planks)).IsEqual(4);
        AssertThat(_crafter.Craft(CreateRecipe(station: ""))).IsFalse();
        AssertThat(_inventory.CountOf(Log)).IsEqual(1);
    }

    [TestCase]
    public void SeveralAtOnceOrNone()
    {
        _inventory.Add(Log, 5);
        AssertThat(_crafter.Craft(CreateRecipe(station: ""), times: 3)).IsFalse();
        AssertThat(_inventory.CountOf(Log)).IsEqual(5);
        AssertThat(_crafter.Craft(CreateRecipe(station: ""), times: 2)).IsTrue();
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
        AssertThat(_crafter.Craft(CreateRecipe(station: ""))).IsFalse();
        AssertThat(_inventory.CountOf(Log)).IsEqual(Log.MaxStack * Inventory.SlotsCount);
    }

    private static Recipe CreateRecipe(StringName station) => TestContent.Keep(new Recipe
    {
        OutputItemId = "planks",
        OutputCount = 4,
        Ingredients = [new Ingredient { ItemId = "log", Count = 2 }],
        Station = station,
    });
}
