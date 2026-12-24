using System.Linq;
using System.Threading.Tasks;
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

    /// <summary>The camera grabs the mouse at each click or turn of the wheel that no screen takes.</summary>
    [TestCase]
    public async Task ClicksAndTheWheelStayInTheScreen()
    {
        SceneTree tree = (SceneTree)Engine.GetMainLoop();
        UiLab lab = AutoFree(GD.Load<PackedScene>("res://dev/labs/ui_lab.tscn").Instantiate<UiLab>())!;
        tree.Root.AddChild(lab);
        LeftoverInput leftover = AutoFree(new LeftoverInput())!;
        tree.Root.AddChild(leftover);
        MouseButton[] buttons = [MouseButton.Left, MouseButton.WheelDown, MouseButton.WheelUp];
        foreach (PanelScreen screen in lab.GetNode<Screens>("Screens").GetChildren().OfType<PanelScreen>().ToList())
        {
            screen.Open();
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            // Some close at once, such as the one of a chest when no chest was chosen.
            if (!screen.Visible)
                continue;
            Vector2 besideThePanel = Vector2.One;
            Vector2 middle = screen.Size / 2.0f;
            foreach (Vector2 position in new[] { besideThePanel, middle })
            {
                foreach (MouseButton button in buttons)
                {
                    Push(button, position, isPressed: true);
                    Push(button, position, isPressed: false);
                    AssertThat(leftover.Count).OverrideFailureMessage($"{screen.GetType().Name} lets {button} through at {position}").IsEqual(0);
                }
            }
            screen.Close();
        }

        void Push(MouseButton button, Vector2 position, bool isPressed) => tree.Root.PushInput(
            new InputEventMouseButton { ButtonIndex = button, Pressed = isPressed, Position = position, GlobalPosition = position },
            inLocalCoords: true);
    }
}
