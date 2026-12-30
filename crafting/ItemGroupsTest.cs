using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class ItemGroupsTest
{
    private readonly ItemGroups _groups = new(TestContent.Items, RecipeCatalog.Load().All);

    [TestCase("bread", "Food")]
    [TestCase("wheat", "Food")]
    [TestCase("log", "Raw materials")]
    [TestCase("planks", "Goods")]
    [TestCase("stone_axe", "Tools")]
    public void PutsAnItemWhereThePlayerLooksForIt(string itemId, string expected) =>
        AssertThat(_groups.All.Single(group => group.Items.Contains(TestContent.Items.Get(itemId))).Name).IsEqual(expected);

    [TestCase]
    public void EveryItemIsInOneGroup()
    {
        List<ItemDefinition> items = _groups.All.SelectMany(group => group.Items).ToList();
        AssertThat(items.Distinct().Count()).IsEqual(items.Count);
        AssertThat(items.Count).IsEqual(TestContent.Items.All.Count);
    }
}
