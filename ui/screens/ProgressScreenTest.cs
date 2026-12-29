using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class ProgressScreenTest
{
    [TestCase]
    public void ShowsTheGoalsOfTheCurrentAndFinishedStages()
    {
        Progression progression = new([CreateStage("First", "Fell a tree"), CreateStage("Second", "Hire somebody")], [], _ => 0);
        ProgressScreen screen = AutoFree(new ProgressScreen(progression, TestContent.Items));
        screen.Show();

        screen._Process(1.0);
        AssertThat(HasText(screen, "Fell a tree")).IsTrue();
        AssertThat(HasText(screen, "Hire somebody")).IsFalse();

        progression.FinishStage();
        screen._Process(1.0);
        AssertThat(HasText(screen, "Hire somebody")).IsTrue();
        FoldableContainer first = screen.FindChildren("*", nameof(FoldableContainer), owned: false).OfType<FoldableContainer>().Single();
        AssertThat(first.Title).IsEqual("First: done");
        AssertThat(HasText(first, "Fell a tree")).IsTrue();

        first.Expand();
        screen._Process(1.0);
        AssertThat(first.IsQueuedForDeletion() || first.Folded).IsFalse();
    }

    private static Stage CreateStage(string name, string goal) =>
        TestContent.Keep(new Stage { Name = name, Goals = [TestContent.Keep(new Goal { Text = goal, Target = "nothing" })] });

    private static bool HasText(Node screen, string text) =>
        screen.FindChildren("*", recursive: true, owned: false).OfType<Label>().Any(label => !label.IsQueuedForDeletion() && label.Text == text);
}
