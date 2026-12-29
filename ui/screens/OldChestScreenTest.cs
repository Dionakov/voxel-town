using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class OldChestScreenTest
{
    [TestCase]
    public void ShowsEverythingThatWasInside()
    {
        OldChestScreen screen = AutoFree(new OldChestScreen(TestContent.Items));
        screen.Show(new OldChestFind([new ItemStack(TestContent.Items.Get("nails"), 12)], 240, Plans: null), "An old map");

        string[] texts = screen.FindChildren("*", recursive: true, owned: false).OfType<Label>().Select(label => label.Text).ToArray();
        AssertThat(texts).Contains("Nails ×12", "240 Toxels", "An old map");
    }
}
