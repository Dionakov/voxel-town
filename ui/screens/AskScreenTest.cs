using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class AskScreenTest
{
    private Screens _screens = null!;
    private AskScreen _ask = null!;
    private int _yesCount;

    [BeforeTest]
    public void BeforeTest()
    {
        _yesCount = 0;
        _screens = new Screens { Hud = new CanvasLayer() };
        _ask = new AskScreen();
        _screens.AddChild(_screens.Hud);
        _screens.AddChild(_ask);
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(_screens);
    }

    [AfterTest]
    public void AfterTest() => _screens.Free();

    [TestCase]
    public void QuestionsWaitForEachOther()
    {
        _ask.Ask("First", "", "Yes", () => _yesCount++);
        _ask.Ask("Second", "", "Yes", () => _yesCount += 10);
        _ask._Process(0.1);
        AssertThat(_screens.IsAnyOpen).IsTrue();
        _ask._Process(0.1);
        Press("Yes");
        AssertThat(_yesCount).IsEqual(1);
        AssertThat(_screens.IsAnyOpen).IsFalse();
        _ask._Process(0.1);
        AssertThat(_screens.IsAnyOpen).IsTrue();
    }

    [TestCase]
    public void ClosingAnswersNothing()
    {
        _ask.Ask("First", "", "Yes", () => _yesCount++);
        _ask._Process(0.1);
        _ask.Close();
        _ask._Process(0.1);
        AssertThat(_screens.IsAnyOpen).IsFalse();
        AssertThat(_yesCount).IsEqual(0);
    }

    [TestCase]
    public void NoIsAnAnswerToo()
    {
        int noCount = 0;
        _ask.Ask("First", "", "Yes", () => _yesCount++, "No", () => noCount++);
        _ask._Process(0.1);
        Press("No");
        AssertThat(noCount).IsEqual(1);
        AssertThat(_yesCount).IsEqual(0);
        AssertThat(_screens.IsAnyOpen).IsFalse();
    }

    private void Press(string text) => _ask.FindChildren("*", nameof(Button), owned: false)
        .OfType<Button>()
        .Single(button => button.Text == text)
        .EmitSignal(BaseButton.SignalName.Pressed);
}
