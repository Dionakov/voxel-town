using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class ScreensTest
{
    [TestCase]
    public void TheHudHidesWhileAScreenIsOpen()
    {
        CanvasLayer hud = AutoFree(new CanvasLayer())!;
        Screens screens = AutoFree(new Screens { Hud = hud })!;
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(screens);
        GameScreen screen = new() { Visible = false };
        screens.AddChild(screen);

        screen.Open();
        AssertThat(screens.IsAnyOpen).IsTrue();
        AssertThat(hud.Visible).IsFalse();

        screen.Close();
        AssertThat(screens.IsAnyOpen).IsFalse();
        AssertThat(hud.Visible).IsTrue();
    }
}
