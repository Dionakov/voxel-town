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

    [TestCase]
    public void TheTextStartsBelowThePanelInItsCorner()
    {
        DebugUi debugUi = AutoFree(GD.Load<PackedScene>("res://debug/debug_ui.tscn").Instantiate<DebugUi>());
        Control panel = AutoFree(new Control { Position = new Vector2(12.0f, 12.0f), Size = new Vector2(200.0f, 60.0f) });
        debugUi.PanelAbove = panel;
        debugUi._Process(0.1);
        AssertThat(debugUi.GetNode<Label>("Label").Position.Y).IsGreater(panel.GetRect().End.Y);
        panel.Visible = false;
        debugUi._Process(0.1);
        AssertThat(debugUi.GetNode<Label>("Label").Position.Y).IsLess(panel.GetRect().End.Y);
    }
}
