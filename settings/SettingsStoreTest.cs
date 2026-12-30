using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class SettingsStoreTest
{
    private const string Path = "user://settings_test.json";

    [AfterTest]
    public void AfterTest() => DirAccess.RemoveAbsolute(Path);

    [TestCase]
    public void KeepsTheSettings()
    {
        GameSettings settings = new() { MouseSpeed = 1.5, FieldOfView = 90.0, ViewDistance = 16, InterfaceScale = 0.8, SoundVolume = 0.3, IsFullscreen = true, IsVsyncOn = false };
        SettingsStore store = new(Path);
        store.Change(settings);
        store.Save();
        AssertThat(new SettingsStore(Path).Current == settings).IsTrue();
    }

    [TestCase]
    public void StartsWithTheDefaults() => AssertThat(new SettingsStore(Path).Current == new GameSettings()).IsTrue();

    [TestCase]
    public void TellsOnlyRealChanges()
    {
        SettingsStore store = new(Path);
        int changes = 0;
        store.Changed += _ => changes += 1;
        store.Change(new GameSettings());
        store.Change(new GameSettings { MouseSpeed = 2.0 });
        AssertThat(changes).IsEqual(1);
    }

    [TestCase]
    public void BringsBackValuesThatMakeNoSense()
    {
        GameSettings settings = GameSettings.Import(new Godot.Collections.Dictionary { ["mouse_speed"] = 900.0, ["view_distance"] = 1.0, ["field_of_view"] = "wide" });
        AssertThat(settings.MouseSpeed).IsEqual(GameSettings.MouseSpeedRange.Max);
        AssertThat(settings.ViewDistance).IsEqual((int)GameSettings.ViewDistanceRange.Min);
        AssertThat(settings.FieldOfView).IsBetween(GameSettings.FieldOfViewRange.Min, GameSettings.FieldOfViewRange.Max);
    }
}
