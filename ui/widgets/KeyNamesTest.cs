using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class KeyNamesTest
{
    [TestCase("toggle_town", "T")]
    [TestCase("hotbar_1", "1")]
    [TestCase("break_block", "Left click")]
    [TestCase("hotbar_next", "Mouse wheel")]
    [TestCase("ui_cancel", "Escape")]
    public void NamesTheKeyOfAnAction(string action, string name) => AssertThat(KeyNames.Get(action)).IsEqual(name);
}
