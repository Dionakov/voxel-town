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
        CanvasLayer hud = AutoFree(new CanvasLayer());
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
        Screens screens = CreateScreens(AutoFree(new CanvasLayer()));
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

    [TestCase]
    public void KeysAreLettersWhileThePlayerTypes()
    {
        Screens screens = CreateScreens(AutoFree(new CanvasLayer()));
        GameScreen screen = AddScreen(screens);
        LineEdit field = Widgets.Field(maxLength: 10, _ => { });
        screen.AddChild(field);
        screen.Open();
        InputEventAction closeKey = new() { Action = "toggle_town", Pressed = true };

        field.Edit();
        screen._Input(closeKey);
        AssertThat(screen.Visible).IsTrue();

        field.Unedit();
        screen._Input(closeKey);
        AssertThat(screen.Visible).IsFalse();
    }

    [TestCase]
    public void TheKeyOpensAScreenOnceItIsUnlocked()
    {
        Screens screens = CreateScreens(AutoFree(new CanvasLayer()));
        KeysScreen keys = new();
        screens.AddChild(keys);
        InputEventAction key = new() { Action = "toggle_keys", Pressed = true };

        screens.IsUnlocked = _ => false;
        keys._Input(key);
        AssertThat(keys.Visible).IsFalse();

        screens.IsUnlocked = _ => true;
        keys._Input(key);
        AssertThat(keys.Visible).IsTrue();
    }

    private static Screens CreateScreens(CanvasLayer hud)
    {
        Screens screens = AutoFree(new Screens { Hud = hud });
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
