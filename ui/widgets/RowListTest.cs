using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class RowListTest
{
    private readonly VBoxContainer _box = new();
    private int _refreshCount;

    [AfterTest]
    public void AfterTest() => _box.Free();

    [TestCase]
    public void RowsFollowTheItemsAndStay()
    {
        RowList<string, Label> list = new(_box, text => new Label { Text = text }, _ => _refreshCount++);
        list.Show(["a", "b", "c"]);
        Node lastRow = _box.GetChild(2);
        list.Show(["c", "a", "d"]);

        AssertThat(string.Concat(_box.GetChildren().OfType<Label>().Select(label => label.Text))).IsEqual("cad");
        AssertThat(_box.GetChild(0)).IsSame(lastRow);
        AssertThat(_refreshCount).IsEqual(6);
    }
}
