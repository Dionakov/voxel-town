using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class PriorityListTest
{
    private const string Miner = "Miner";

    [TestCase]
    public void DraggingAGoodPutsItFirstAndAutoForgetsIt()
    {
        TestTown town = new();
        foreach (WorkTask task in town.Town.Goals.Tasks.Where(task => task.Job == Miner))
        {
            town.Town.Goals.SetGoal(task, 40);
        }
        town.Give("iron_ore", 30);
        Priorities priorities = town.Town.Priorities;
        PriorityList list = AutoFree(new PriorityList(priorities, TestContent.Items));
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(list);
        list.ShowGroup(Miner);
        list.Refresh(priorities.ListDuties());
        AssertThat(ListIds().Last()).IsEqual("iron_ore");
        List<PriorityRow> rows = list.FindChildren("*", nameof(HBoxContainer), owned: false).OfType<PriorityRow>().ToList();
        AssertThat(rows[0]._CanDropData(Vector2.Zero, rows[^1])).IsTrue();
        rows[0]._DropData(Vector2.Zero, rows[^1]);
        AssertThat(ListIds().First()).IsEqual("iron_ore");
        AssertThat(priorities.HasOrder(Miner)).IsTrue();
        Press("Auto");
        AssertThat(ListIds().Last()).IsEqual("iron_ore");
        AssertThat(priorities.HasOrder(Miner)).IsFalse();
        town.Free();

        IEnumerable<string> ListIds() => priorities.ListFor(Miner, priorities.ListDuties()).Select(duty => duty.Id);

        void Press(string text) => list.FindChildren("*", nameof(Button), owned: false).OfType<Button>().Single(button => button.Text == text)
            .EmitSignal(BaseButton.SignalName.Pressed);
    }
}
