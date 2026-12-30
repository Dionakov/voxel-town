using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class ButtonSoundsTest
{
    [TestCase]
    public void AButtonThatComesLaterClicks()
    {
        Node root = ((SceneTree)Engine.GetMainLoop()).Root;
        ButtonSounds sounds = AutoFree(new ButtonSounds());
        Button button = AutoFree(new Button());
        root.AddChild(sounds);
        root.AddChild(button);

        button.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(sounds.Playing).IsTrue();
    }
}
