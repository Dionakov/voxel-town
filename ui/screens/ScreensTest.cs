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
        Screens screens = CreateScreens(hud);
        GameScreen screen = AddScreen(screens);

        screen.Open();
        AssertThat(screens.IsAnyOpen).IsTrue();
        AssertThat(hud.Visible).IsFalse();

        screen.Close();
        AssertThat(screens.IsAnyOpen).IsFalse();
        AssertThat(hud.Visible).IsTrue();
    }

    [TestCase]
    public void AScreenOverAnotherGoesBackToIt()
    {
        Screens screens = CreateScreens(AutoFree(new CanvasLayer())!);
        GameScreen menu = AddScreen(screens);
        GameScreen settings = AddScreen(screens);
        menu.Open();

        settings.OpenOver(menu);
        AssertThat(menu.Visible).IsFalse();
        AssertThat(settings.Visible).IsTrue();

        settings.Close();
        AssertThat(menu.Visible).IsTrue();
        menu.Close();
        AssertThat(screens.IsAnyOpen).IsFalse();
    }

    private static Screens CreateScreens(CanvasLayer hud)
    {
        Screens screens = AutoFree(new Screens { Hud = hud })!;
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(screens);
        return screens;
    }

    private static GameScreen AddScreen(Screens screens)
    {
        GameScreen screen = new() { Visible = false };
        screens.AddChild(screen);
        return screen;
    }
}
