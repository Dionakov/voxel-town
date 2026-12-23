using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class UiLabTest
{
    /// <summary>Catches a screen that breaks when it opens, or a refresh that doesn't work.</summary>
    [TestCase]
    public void EveryScreenOpensAndCloses()
    {
        SceneTree tree = (SceneTree)Engine.GetMainLoop();
        UiLab lab = AutoFree(GD.Load<PackedScene>("res://dev/labs/ui_lab.tscn").Instantiate<UiLab>())!;
        tree.Root.AddChild(lab);
        Screens screens = lab.GetNode<Screens>("Screens");
        foreach (GameScreen screen in screens.GetChildren().OfType<GameScreen>().ToList())
        {
            screen.Open();
            screen._Process(1.0);
            if (screen.Visible)
            {
                screen.Close();
            }
            AssertThat(screens.IsAnyOpen).OverrideFailureMessage($"{screen.GetType().Name} stays open").IsFalse();
        }
        AssertThat(tree.Paused).IsFalse();
    }
}
