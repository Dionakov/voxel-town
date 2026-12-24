using System.Linq;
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
    public void SaysWhereSeedsGo() => AssertThat(Describe("wheat_seeds")).Contains("grass or dirt");

    private string Describe(string itemId) =>
        string.Join("\n", new ItemFacts(RecipeCatalog.Load().All, TestContent.Items, _progression).List(TestContent.Items.Get(itemId)));
}
