using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public partial class ItemCatalogTest
{
    [TestCase]
    public void ItemsAreRegistered()
    {
        AssertThat(TestContent.Items.All).IsNotEmpty();
    }

    [TestCase]
    public void EveryItemIsComplete()
    {
        foreach (ItemDefinition item in TestContent.Items.All)
        {
            string label = item.ResourcePath.GetFile();
            AssertThat(item.DisplayName).AppendFailureMessage(label).IsNotEmpty();
            AssertThat(item.MaxStack).AppendFailureMessage(label).IsGreaterEqual(1);
            AssertThat(item.Mesh).AppendFailureMessage(label + " has a mesh").IsNotNull();
            if (item.Block == null)
            {
                AssertThat(item.Icon).AppendFailureMessage(label + " needs an icon: it isn't a block").IsNotNull();
            }
        }
    }

    [TestCase]
    public void EveryDropIsARegisteredItemWithValidCounts()
    {
        foreach (BlockType block in BlockRegistry.BlockTypes)
        {
            foreach (Drop drop in block.Drops)
            {
                string label = $"{block.Key} drops {drop.ItemId}";
                ItemDefinition? item = TestContent.Items.Find(drop.ItemId);
                AssertThat(item).AppendFailureMessage(label + ": no such item").IsNotNull();
                if (item == null)
                    continue;
                AssertThat(drop.MinCount).AppendFailureMessage(label).IsBetween(0, drop.MaxCount);
                AssertThat(drop.MaxCount).AppendFailureMessage(label + ": above max_stack").IsLessEqual(item.MaxStack);
                AssertThat(drop.Chance).AppendFailureMessage(label).IsBetween(0.0, 1.0);
            }
        }
    }
}
