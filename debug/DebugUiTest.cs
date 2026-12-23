using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class DebugUiTest
{
    [TestCase]
    public void ShowsItsTextWithoutAWorldOrAPlayer()
    {
        DebugUi debugUi = AutoFree(GD.Load<PackedScene>("res://debug/debug_ui.tscn").Instantiate<DebugUi>());

        debugUi._Ready();
        debugUi._Process(0.1);

        AssertString(debugUi.GetNode<Label>("Label").Text).Contains("Selected item: Empty");
    }
}
