using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class CraftQueueTest
{
    [TestCase]
    public void AClickCancelsAnOrder()
    {
        RecipeCatalog recipes = RecipeCatalog.Load();
        Inventory inventory = new(TestContent.Items);
        inventory.Add(TestContent.Items.Get("log"), 10);
        Crafter crafter = new(inventory, TestContent.Items, recipes.All, _ => true, _ => true);
        CraftQueue queue = AutoFree(new CraftQueue(crafter, TestContent.Items));
        crafter.Craft(recipes.All.Single(recipe => recipe.Id == "planks"), times: 5);
        crafter.Craft(recipes.All.Single(recipe => recipe.Id == "door"));
        queue.Refresh();
        AssertThat(ListTexts(queue)).ContainsExactly("×5", "×1");
        Find(queue)[0].EmitSignal(BaseButton.SignalName.Pressed);
        queue.Refresh();
        AssertThat(ListTexts(queue)).ContainsExactly("×1");
        AssertThat(crafter.Orders.Single().Recipe.Id).IsEqual("door");
    }

    private static string[] ListTexts(CraftQueue queue) => Find(queue).Select(button => button.Text).ToArray();

    private static CraftOrderButton[] Find(CraftQueue queue) =>
        queue.FindChildren("*", recursive: true, owned: false).OfType<CraftOrderButton>().ToArray();
}
