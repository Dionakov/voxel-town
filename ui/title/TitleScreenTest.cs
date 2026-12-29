using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class TitleScreenTest
{
    [TestCase]
    public void NoKeyClosesIt()
    {
        TitleScreen title = AutoFree(GD.Load<PackedScene>(TitleScreen.ScenePath).Instantiate<TitleScreen>());
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(title);
        AssertThat(title.Visible).IsTrue();
        title.GetViewport().PushInput(new InputEventAction { Action = "ui_cancel", Pressed = true });
        AssertThat(title.Visible).IsTrue();
    }

    [TestCase]
    public void ASeedIsANumberOrAText()
    {
        AssertThat(TitleScreen.ReadSeed(" -42 ")).IsEqual(-42);
        AssertThat(TitleScreen.ReadSeed("")).IsEqual(0);
        AssertThat(TitleScreen.ReadSeed("cozy town")).IsEqual(TitleScreen.ReadSeed("cozy town"));
        AssertThat(TitleScreen.ReadSeed("cozy town")).IsNotEqual(TitleScreen.ReadSeed("cozy towns"));
    }
}
