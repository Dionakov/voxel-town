using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class ItemFactsTest
{
    private readonly Progression _progression = new(Progression.LoadStages(), [], _ => 0);

    [TestCase]
    public void SaysWhatFoodGivesBack() => AssertThat(Describe("apple")).Contains("Food: gives back 15");

    [TestCase]
    public void NamesOnlyTheRecipesThatAreUnlocked()
    {
        AssertThat(Describe("planks")).Contains("bed").NotContains("chest");
        _progression.FinishStage();
        AssertThat(Describe("planks")).Contains("chest");
    }

    [TestCase]
    public void SaysWhereSeedsGo()
    {
        AssertThat(Describe("wheat_seeds")).Contains("in a field");
        AssertThat(Describe("apple_seeds")).Contains("villagers plant the rest");
        AssertThat(Describe("tree_seeds")).Contains("on grass or dirt").NotContains("field");
    }

    [TestCase]
    public void SaysHowLongPlantsGrow()
    {
        AssertThat(Describe("wheat_seeds")).Contains("Grows in 5 min");
        AssertThat(Describe("tree_seeds")).Contains("Grows in 15 min");
        AssertThat(Describe("planks")).NotContains("Grows");
    }

    private string Describe(string itemId) =>
        string.Join("\n", new ItemFacts(RecipeCatalog.Load().All, TestContent.Items, _progression).List(TestContent.Items.Get(itemId)));
}
