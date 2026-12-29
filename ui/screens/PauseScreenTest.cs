using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class PauseScreenTest
{
    private readonly SceneTree _tree = (SceneTree)Engine.GetMainLoop();

    [AfterTest]
    public void AfterTest() => _tree.Paused = false;

    [TestCase]
    public void TheGameStaysPausedWhileASettingChanges()
    {
        Screens screens = AutoFree(new Screens { Hud = AutoFree(new CanvasLayer()) });
        _tree.Root.AddChild(screens);
        SettingsScreen settings = new(new SettingsStore("user://pause_screen_test.json"), sceneViewDistance: 32);
        KeysScreen keys = new();
        PauseScreen pause = new(settings, keys, () => true, () => { }, () => { });
        screens.AddChild(settings);
        screens.AddChild(keys);
        screens.AddChild(pause);

        pause.Open();
        AssertThat(_tree.Paused).IsTrue();
        keys.OpenOver(pause);
        AssertThat(_tree.Paused).IsTrue();
        keys.Close();
        AssertThat(pause.Visible).IsTrue();
        pause.Close();
        AssertThat(_tree.Paused).IsFalse();
    }
}
