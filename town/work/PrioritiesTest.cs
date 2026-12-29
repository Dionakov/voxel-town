using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class PrioritiesTest
{
    private const string Miner = "Miner";

    private TestTown _town = null!;
    private Priorities _priorities = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _town = new TestTown();
        _priorities = _town.Town.Priorities;
        SetGoal("iron_ore", 10);
        SetGoal("stone", 40);
        _town.Give("iron_ore", 5);
        AddNode(new Vector3I(9, 1, 3), "node_stone_normal");
        AddNode(new Vector3I(9, 1, -5), "node_iron_normal");
    }

    [AfterTest]
    public void AfterTest() => _town.Free();

    [TestCase]
    public void WithoutAnOrderWhatTheTownLacksMostComesFirst() =>
        AssertThat(ListToDo(_town.AddWorker(Miner))).ContainsExactly("stone", "iron_ore");

    [TestCase]
    public void MinersDropTheirWorkForWhatThePlayerPutsFirst()
    {
        Villager miner = _town.AddWorker(Miner);
        _town.TickFor(seconds: 1.0);
        AssertThat(miner.Worker.DutyId).IsEqual("stone");
        _priorities.SetOrder(Miner, ["iron_ore", "stone"]);
        _town.TickFor(seconds: 1.0);
        AssertThat(miner.Worker.DutyId).IsEqual("iron_ore");
        _town.Give("iron_ore", 100);
        AssertThat(ListToDo(miner)).ContainsExactly("stone");
    }

    [TestCase]
    public void AMealIsNotInterrupted()
    {
        _town.Give("bread", 10);
        Villager miner = _town.AddWorker(Miner);
        miner.Worker.Needs.Restore(food: 10.0, rest: Needs.Max);
        _town.TickFor(seconds: 1.0);
        AssertThat(miner.Worker.Status).IsEqual("Eating");
        _priorities.SetOrder(Miner, ["iron_ore"]);
        AssertThat(miner.Worker.Status).IsEqual("Eating");
        AssertThat(miner.Worker.IsBusy).IsTrue();
    }

    [TestCase]
    public void AVillagerWithAnOrderDoesNotFollowTheOthers()
    {
        Villager miner = _town.AddWorker(Miner);
        Villager other = _town.AddWorker(Miner);
        _priorities.SetOrder(Miner, ["iron_ore", "stone"]);
        _priorities.SetOrder(miner.Worker, ["stone", "iron_ore"]);
        AssertThat(ListToDo(miner)).ContainsExactly("stone", "iron_ore");
        AssertThat(ListToDo(other)).ContainsExactly("iron_ore", "stone");
        _priorities.SetOrder(miner.Worker, null);
        AssertThat(ListToDo(miner)).ContainsExactly("iron_ore", "stone");
    }

    [TestCase]
    public void AnotherJobEndsTheOrderOfAVillager()
    {
        Villager miner = _town.AddWorker(Miner);
        _priorities.SetOrder(miner.Worker, ["iron_ore"]);
        miner.Worker.ChangeJob("Baker");
        AssertThat(miner.Worker.OwnOrder == null).IsTrue();
    }

    [TestCase]
    public void WithAForemanACrewTakesTheFirstJobThatCanBeDone()
    {
        CrewType crew = _town.Town.Crews.Types.Single(type => type.Jobs.Contains(Miner));
        Villager worker = _town.AddWorker(Jobs.None);
        worker.Worker.ChangeJob("Smith", crew.Id);
        _priorities.SetOrder(crew.Id, ["iron", "iron_ore", "stone"]);
        AssertThat(ListToDo(worker)).NotContains("iron_ore");
        Villager foreman = _town.AddWorker(Jobs.None);
        foreman.Worker.ChangeJob(Jobs.Foreman, crew.Id);
        _town.Give("stone_pickaxe", 1);
        AssertThat(ListToDo(worker)).Contains("iron_ore");
        _town.TickFor(seconds: 3.0);
        AssertThat(worker.Worker.DutyId).IsEqual("iron_ore");
        AssertThat(worker.Worker.Job).IsEqual(Miner);
    }

    [TestCase]
    public void ASaveKeepsTheOrders()
    {
        Villager miner = _town.AddWorker(Miner);
        _priorities.SetOrder(Miner, ["iron_ore", "stone"]);
        _priorities.SetOrder(miner.Worker, ["stone"]);
        PrioritiesState state = TestSave.Reload(_town.Town.GetState()).Priorities;
        AssertThat(state.GroupOrders[Miner]).ContainsExactly("iron_ore", "stone");
        AssertThat(TestSave.Reload(miner.Worker.GetState()).OwnOrder!).ContainsExactly("stone");
    }

    private IEnumerable<string> ListToDo(Villager villager) => _priorities.ListToDo(villager.Worker).Select(duty => duty.Id);

    private void SetGoal(string taskId, int goal) => _town.Town.Goals.SetGoal(_town.Town.Goals.Tasks.Single(task => task.Id == taskId), goal);

    private void AddNode(Vector3I node, string blockKey)
    {
        foreach (Vector3I cell in NodeFootprint.GetCells(node))
        {
            _town.Blocks.Set(cell, cell == node ? blockKey : "node_filler");
        }
    }
}
